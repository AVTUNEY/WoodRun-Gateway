using System.Globalization;
using WoodRun.Pdk.Logging;

namespace WoodRun.Plugins.Observability.Zipkin;

internal sealed class ZipkinSpanFinisher(ZipkinConfig config, ZipkinReporter reporter, string nodeId)
{
    private const string RewriteStart = "krs";
    private const string RewriteFinish = "krf";
    private const string AccessStart = "kas";
    private const string AccessFinish = "kaf";
    private const string HeaderFilterFinish = "khf";
    private const string BodyFilterStart = "kbs";
    private const string BodyFilterFinish = "kbf";
    private const string PrereadFinish = "kpf";

    private readonly ZipkinBalancerSpans _balancer = new(reporter);

    public void Finish(in ZipkinLogInput input, long now)
    {
        var state = input.State;
        var request = state.RequestSpan;
        var proxy = state.ProxySpanAt(now);
        state.NameSpans();
        var phases = input.Phases;
        var proxyFinish = Microseconds(phases.BodyFilterEndedAt) ?? now;
        if (config.HasAnnotations && phases is { RewriteStart: { } rewriteStart, RewriteTime: { } rewriteTime })
        {
            request.Annotate(RewriteFinish, (rewriteStart + rewriteTime) * ZipkinRequestSpans.MicrosecondsPerMillisecond);
        }

        if (input.IsHttp)
        {
            RecordHttpPhases(state, phases, proxyFinish, now);
        }
        else
        {
            RecordStreamPhases(proxy, phases, proxyFinish);
        }

        _balancer.Report(input);
        TagRequest(input);
        ZipkinServiceTags.Apply(proxy, input);
        proxy.Finish(proxyFinish);
        reporter.Report(proxy);
        request.Finish(now);
        reporter.Report(request);
    }

    public static void FinishHeaderFilter(ZipkinRequestState state, PhaseTimes phases, bool annotate)
    {
        if (state.HeaderFilterFinished || Microseconds(phases.BodyFilterStart) is not { } bodyStart)
        {
            return;
        }

        if (annotate && state.ProxySpan is { } proxy)
        {
            proxy.Annotate(HeaderFilterFinish, bodyStart);
            proxy.Annotate(BodyFilterStart, bodyStart);
        }

        state.HeaderFilterFinished = true;
    }

    private void RecordHttpPhases(ZipkinRequestState state, PhaseTimes phases, long proxyFinish, long now)
    {
        var request = state.RequestSpan;
        var proxy = state.ProxySpan!;
        FinishHeaderFilter(state, phases, config.HasAnnotations);
        if (config.HasAnnotations)
        {
            request.Annotate(RewriteStart, Microseconds(phases.RewriteStart) ?? request.Timestamp);
            proxy.Annotate(AccessStart, Microseconds(phases.AccessStart) ?? proxy.Timestamp);
            proxy.Annotate(AccessFinish, Microseconds(phases.AccessEndedAt) ?? proxyFinish);
            if (!state.HeaderFilterFinished)
            {
                proxy.Annotate(HeaderFilterFinish, now);
                state.HeaderFilterFinished = true;
            }

            proxy.Annotate(BodyFilterFinish, now);
        }
        else if (config.HasDurationTags)
        {
            request.SetTag(ZipkinTags.RewriteDuration, Text(phases.RewriteTime));
            proxy.SetTag(ZipkinTags.AccessDuration, Text(phases.AccessTime));
            proxy.SetTag(ZipkinTags.HeaderFilterDuration, Text(phases.HeaderFilterTime));
            proxy.SetTag(ZipkinTags.BodyFilterDuration, Text(phases.BodyFilterTime));
        }
    }

    private void RecordStreamPhases(ZipkinSpan proxy, PhaseTimes phases, long proxyFinish)
    {
        if (config.HasAnnotations)
        {
            proxy.Annotate(PrereadFinish, Microseconds(phases.PrereadEndedAt) ?? proxyFinish);
        }
        else if (config.HasDurationTags)
        {
            proxy.SetTag(ZipkinTags.PrereadDuration, Text(phases.PrereadTime));
        }
    }

    private void TagRequest(in ZipkinLogInput input)
    {
        var request = input.State.RequestSpan;
        if (input.Status is { } status)
        {
            request.SetTag(ZipkinTags.HttpStatusCode, status.ToString(CultureInfo.InvariantCulture));
        }

        if (input.Consumer is { } consumer)
        {
            request.SetTag(ZipkinTags.Consumer, consumer.Id);
        }

        if (config.IncludeCredential && input.Credential is { } credential)
        {
            request.SetTag(ZipkinTags.Credential, credential.Id);
        }

        request.SetTag(ZipkinTags.NodeId, nodeId);
    }

    private static long? Microseconds(long? milliseconds) => milliseconds * ZipkinRequestSpans.MicrosecondsPerMillisecond;

    private static string? Text(long? value) => value?.ToString(CultureInfo.InvariantCulture);
}
