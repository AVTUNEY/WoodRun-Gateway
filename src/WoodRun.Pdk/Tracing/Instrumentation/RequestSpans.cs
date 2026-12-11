using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Globalization;
using Microsoft.AspNetCore.Http;
using WoodRun.Pdk.Context;

namespace WoodRun.Pdk.Tracing.Instrumentation;

public sealed class RequestSpans
{
    private const double UnsignedRange = 18446744073709551616d;
    private readonly ConcurrentQueue<GatewaySpan> _spans = new();

    public RequestSpans(TraceOptions options, PluginContext context)
    {
        Options = options;
        TraceId = TraceIds.NewTraceId();
        Sampled = Decide(TraceId, options.Rate);
        Root = new("woodrun", 2, TraceIds.NewSpanId(), null, Now());
        _spans.Enqueue(Root);
        BalancerId = options.Enabled("balancer") ? TraceIds.NewSpanId() : null;
        var request = context.Http.Request;
        Root.Set("http.method", request.Method);
        Root.Set("http.url", string.Create(CultureInfo.InvariantCulture, $"{request.Scheme}://{request.Host.Host}{request.PathBase}{request.Path}{request.QueryString}"));
        Root.Set("http.host", request.Host.Host);
        Root.Set("http.scheme", request.Scheme);
        Root.Set("http.flavor", request.Protocol switch { "HTTP/2" => "2.0", "HTTP/3" => "3.0", _ => request.Protocol.StartsWith("HTTP/", StringComparison.Ordinal) ? request.Protocol[5..] : request.Protocol });
        Root.Set("http.client_ip", context.Client.ForwardedIp?.ToString());
        Root.Set("net.peer.ip", context.Client.Ip?.ToString());
        Root.Set("woodrun.request.id", context.RequestId);
    }

    public TraceOptions Options { get; }

    public byte[] TraceId { get; private set; }

    public bool Sampled { get; private set; }

    public GatewaySpan Root { get; }

    public byte[]? BalancerId { get; }

    public IEnumerable<GatewaySpan> Completed => _spans;

    public static long Now() => (TimeProvider.System.GetUtcNow().UtcTicks - DateTimeOffset.UnixEpoch.UtcTicks) * 100;

    public void Propagate(TraceContext trace, double? rate)
    {
        TraceId = trace.TraceId ?? TraceId;
        Root.ParentId = trace.SpanId ?? trace.ParentId;
        Sampled = trace.ShouldSample != false && Decide(TraceId, rate ?? Options.Rate);
        trace.TraceId = TraceId;
        trace.ParentId = BalancerId is null ? Root.ParentId : Root.Id;
        trace.SpanId = BalancerId ?? Root.Id;
        trace.ShouldSample = Sampled;
    }

    public GatewaySpan? Begin(string instrument, string name, int kind = 1) =>
        Options.Enabled(instrument) ? Add(name, kind, TraceIds.NewSpanId(), Root.Id, Now()) : null;

    public TraceInvocation? Plugin(string phase, string name)
    {
        var span = Options.PluginName(phase, name) is { } spanName ? Add(spanName, 1, TraceIds.NewSpanId(), Root.Id, Now()) : null;
        return span is not null || Options.Current is not null ? new(this, span, Options.Current) : null;
    }

    public GatewaySpan Add(string name, int kind, byte[] id, byte[] parent, long start)
    {
        var span = new GatewaySpan(name, kind, id, parent, start);
        _spans.Enqueue(span);
        return span;
    }

    public void Finish(PluginContext context)
    {
        var end = Now();
        Root.Set("http.status_code", context.Http.Response.StatusCode);
        Root.Set("http.route", context.Route?.Paths is { Count: > 0 } paths ? paths[0] : "");
        Root.Finish(end);
        if (BalancerId is not null && context.Log.Tries is { } tries)
        {
            for (var i = 0; i < tries.Count; i++)
            {
                AddTry(tries[i], i + 1, i + 1 == tries.Count, end);
            }
        }
    }

    private void AddTry(Logging.UpstreamTry attempt, int number, bool last, long end)
    {
        var span = Add("woodrun.balancer", 3, last && attempt.State is null ? BalancerId! : TraceIds.NewSpanId(), Root.Id, attempt.BalancerStartNanoseconds);
        span.Set("try_count", number);
        span.Set("net.peer.ip", attempt.Ip);
        span.Set("net.peer.port", attempt.Port);
        span.Set("net.peer.name", attempt.Hostname);
        if (attempt.Code is { } status)
        {
            span.Set("http.status_code", status);
            span.Failed = true;
        }

        span.Finish(last && attempt.State is null ? end : span.Started + attempt.BalancerLatencyNanoseconds);
    }

    internal static bool Decide(byte[] id, double rate) => rate >= 1 || rate > 0 && id.Length >= sizeof(ulong) &&
        BinaryPrimitives.ReadUInt64LittleEndian(id) < rate * UnsignedRange;
}
