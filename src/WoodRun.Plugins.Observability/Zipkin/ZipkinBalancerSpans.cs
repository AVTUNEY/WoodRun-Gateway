using System.Globalization;

namespace WoodRun.Plugins.Observability.Zipkin;

internal sealed class ZipkinBalancerSpans(ZipkinReporter reporter)
{
    private const string BalancerTryPrefix = " (balancer try ";
    private const string BalancerTrySuffix = ")";
    private const string True = "true";

    public void Report(in ZipkinLogInput input)
    {
        if (input.Tries is not { } tries)
        {
            return;
        }

        var request = input.State.RequestSpan;
        for (var index = 0; index < tries.Count; index++)
        {
            reporter.Report(TrySpan(input, request, index));
        }

        var proxy = input.State.ProxySpan!;
        var last = tries.Count > 0 ? tries[^1] : null;
        proxy.SetTag(ZipkinTags.PeerHostname, last?.Hostname);
        proxy.Ip = last?.Ip;
        proxy.Port = last?.Port ?? input.Service?.Port;
    }

    private static ZipkinSpan TrySpan(in ZipkinLogInput input, ZipkinSpan request, int index)
    {
        var attempt = input.Tries![index];
        var number = (index + 1).ToString(CultureInfo.InvariantCulture);
        var span = request.NewChild(ZipkinSpan.Client, attempt.BalancerStart * ZipkinRequestSpans.MicrosecondsPerMillisecond);
        span.Name = string.Concat(request.Name, BalancerTryPrefix, number, BalancerTrySuffix);
        span.Ip = attempt.Ip;
        span.Port = attempt.Port;
        span.SetTag(ZipkinTags.BalancerTry, number);
        if (index < input.Tries.Count - 1)
        {
            span.SetTag(ZipkinTags.Error, True);
            span.SetTag(ZipkinTags.BalancerState, attempt.State);
            span.SetTag(ZipkinTags.HttpStatusCode, attempt.Code?.ToString(CultureInfo.InvariantCulture));
        }

        ZipkinServiceTags.Apply(span, input);
        span.Finish((attempt.BalancerStart + attempt.BalancerLatency) * ZipkinRequestSpans.MicrosecondsPerMillisecond);
        return span;
    }
}
