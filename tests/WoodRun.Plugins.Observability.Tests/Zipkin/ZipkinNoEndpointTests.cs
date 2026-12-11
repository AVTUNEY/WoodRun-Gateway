using System.Net;
using WoodRun.Plugins.Observability.Tests.Support;

namespace WoodRun.Plugins.Observability.Tests.Zipkin;

public sealed class ZipkinNoEndpointTests
{
    private const string Prefix = "http integration tests with zipkin server (no http_endpoint) ";
    private const int W3cTraceIdLength = 32;

    public static TheoryData<int> ByteCounts => [8, 16];

    [Theory(DisplayName = Prefix + "propagates tracing headers (b3 request)")]
    [MemberData(nameof(ByteCounts))]
    public async Task Propagates_b3_headers(int byteCount)
    {
        await using var zipkin = await StartAsync(byteCount);
        var traceId = ZipkinIds.TraceId(byteCount);

        var response = await zipkin.GetAsync("http-route", "/", ("x-b3-sampled", "1"), ("x-b3-traceid", traceId));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal(traceId, response.UpstreamHeader("x-b3-traceid"));
        Assert.Matches(Traceparent(traceId), response.UpstreamHeader("traceparent"));
    }

    [Theory(DisplayName = Prefix + "propagates tracing headers (b3-single request) with parent_id")]
    [MemberData(nameof(ByteCounts))]
    public async Task Propagates_b3_single_with_parent(int byteCount)
    {
        await using var zipkin = await StartAsync(byteCount);
        var traceId = ZipkinIds.TraceId(byteCount);

        var response = await zipkin.GetAsync("http-route", "/", ("b3", $"{traceId}-{ZipkinIds.SpanId()}-1-{ZipkinIds.SpanId()}"));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Matches($"{traceId}-[0-9a-f]+-1-[0-9a-f]+", response.UpstreamHeader("b3"));
        Assert.Matches(Traceparent(traceId), response.UpstreamHeader("traceparent"));
    }

    [Theory(DisplayName = Prefix + "propagates tracing headers (b3-single request) without parent_id")]
    [MemberData(nameof(ByteCounts))]
    public async Task Propagates_b3_single_without_parent(int byteCount)
    {
        await using var zipkin = await StartAsync(byteCount);
        var traceId = ZipkinIds.TraceId(byteCount);

        var response = await zipkin.GetAsync("http-route", "/", ("b3", $"{traceId}-{ZipkinIds.SpanId()}-1"));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Matches($"{traceId}-[0-9a-f]+-1-[0-9a-f]+", response.UpstreamHeader("b3"));
        Assert.Matches(Traceparent(traceId), response.UpstreamHeader("traceparent"));
    }

    [Theory(DisplayName = Prefix + "propagates w3c tracing headers")]
    [MemberData(nameof(ByteCounts))]
    public async Task Propagates_w3c_headers(int byteCount)
    {
        await using var zipkin = await StartAsync(byteCount);
        var traceId = ZipkinIds.TraceId(16);

        var response = await zipkin.GetAsync("http-route", "/", ("traceparent", $"00-{traceId}-{ZipkinIds.SpanId()}-01"));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Matches(Traceparent(traceId), response.UpstreamHeader("traceparent"));
    }

    [Theory(DisplayName = Prefix + "propagates jaeger tracing headers")]
    [MemberData(nameof(ByteCounts))]
    public async Task Propagates_jaeger_headers(int byteCount)
    {
        await using var zipkin = await StartAsync(byteCount);
        var (traceId, spanId) = (ZipkinIds.TraceId(byteCount), ZipkinIds.SpanId());

        var response = await zipkin.GetAsync("http-route", "/", ("uber-trace-id", $"{traceId}:{spanId}:{ZipkinIds.SpanId()}:1"));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Matches($"{ZipkinIds.ToLength(traceId, byteCount * 2)}:[0-9a-f]+:{spanId}:01", response.UpstreamHeader("uber-trace-id"));
    }

    [Theory(DisplayName = Prefix + "propagates ot headers")]
    [MemberData(nameof(ByteCounts))]
    public async Task Propagates_ot_headers(int byteCount)
    {
        await using var zipkin = await StartAsync(byteCount);
        var traceId = ZipkinIds.TraceId(byteCount);

        var response = await zipkin.GetAsync("http-route", "/", ("ot-tracer-traceid", traceId), ("ot-tracer-spanid", ZipkinIds.SpanId()), ("ot-tracer-sampled", "1"));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal(ZipkinIds.ToLength(traceId, byteCount * 2), response.UpstreamHeader("ot-tracer-traceid"));
    }

    private static string Traceparent(string traceId) => $"00-{ZipkinIds.ToLength(traceId, W3cTraceIdLength)}-[0-9a-f]+-01";

    private static Task<ZipkinEnvironment> StartAsync(int byteCount) =>
        ZipkinEnvironment.StartAsync((_, port) => ZipkinConfigs.Document(
            [ZipkinConfigs.Service(ZipkinConfigs.HttpService, ZipkinConfigs.HttpUrl(port), ZipkinConfigs.Route("http-route-main", "http-route"))],
            [ZipkinConfigs.Plugin($$"""{"sample_ratio":1,"traceid_byte_count":{{byteCount}},"static_tags":[{"name":"static","value":"ok"}],"header_type":"w3c"}""", ZipkinConfigs.AllProtocols)]));
}
