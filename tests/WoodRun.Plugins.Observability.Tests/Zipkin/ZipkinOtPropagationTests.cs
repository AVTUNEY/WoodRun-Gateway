using System.Net;
using WoodRun.Plugins.Observability.Tests.Support;
using static WoodRun.Plugins.Observability.Tests.Support.ZipkinSpanAssertions;

namespace WoodRun.Plugins.Observability.Tests.Zipkin;

public sealed class ZipkinOtPropagationTests(ZipkinIntegrationFixture fixture) : IClassFixture<ZipkinIntegrationFixture>
{
    private const string Prefix = "http integration tests with zipkin server ot header propagation ";
    private const int NonMatchedTraceIdBytes = 8;

    [Theory(DisplayName = Prefix + "works on regular calls")]
    [MemberData(nameof(ZipkinIntegrationFixture.Variants), MemberType = typeof(ZipkinIntegrationFixture))]
    public async Task Works_on_regular_calls(int byteCount, string propagation)
    {
        var zipkin = await fixture.StartAsync(byteCount, propagation);
        var (traceId, spanId) = (ZipkinIds.TraceId(byteCount), ZipkinIds.SpanId());

        var response = await zipkin.GetAsync(ZipkinIntegrationConfig.RouteHost, "/", ("ot-tracer-traceid", traceId), ("ot-tracer-spanid", spanId), ("ot-tracer-sampled", "1"));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal(ZipkinIds.ToLength(traceId, byteCount * 2), response.UpstreamHeader("ot-tracer-traceid"));
        var spans = await zipkin.Collector.TraceAsync(traceId, 3);
        Assert.Equal(traceId, Text(Span(spans, "get"), "traceId"));
        Assert.Equal(traceId, Text(Span(spans, "get (proxy)"), "traceId"));
        Assert.Equal(traceId, Text(Span(spans, "get (balancer try 1)"), "traceId"));
    }

    [Theory(DisplayName = Prefix + "works on non-matched requests")]
    [MemberData(nameof(ZipkinIntegrationFixture.Variants), MemberType = typeof(ZipkinIntegrationFixture))]
    public async Task Works_on_non_matched_requests(int byteCount, string propagation)
    {
        var zipkin = await fixture.StartAsync(byteCount, propagation);
        var (traceId, spanId) = (ZipkinIds.TraceId(NonMatchedTraceIdBytes), ZipkinIds.SpanId());

        var response = await zipkin.GetAsync(null, "/foobar", ("ot-tracer-traceid", traceId), ("ot-tracer-spanid", spanId), ("ot-tracer-sampled", "1"));

        Assert.Equal(HttpStatusCode.NotFound, response.Status);
        var spans = await zipkin.Collector.TraceAsync(traceId, 2);
        Assert.Null(Find(spans, "get (balancer try 1)"));
        Assert.Equal(traceId, Text(Span(spans, "get"), "traceId"));
        Assert.Equal(traceId, Text(Span(spans, "get (proxy)"), "traceId"));
    }
}
