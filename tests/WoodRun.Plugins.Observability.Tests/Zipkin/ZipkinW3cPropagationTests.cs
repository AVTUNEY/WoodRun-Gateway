using System.Net;
using WoodRun.Plugins.Observability.Tests.Support;
using static WoodRun.Plugins.Observability.Tests.Support.ZipkinSpanAssertions;

namespace WoodRun.Plugins.Observability.Tests.Zipkin;

public sealed class ZipkinW3cPropagationTests(ZipkinIntegrationFixture fixture) : IClassFixture<ZipkinIntegrationFixture>
{
    private const string Prefix = "http integration tests with zipkin server w3c traceparent header propagation ";
    private const int W3cTraceIdBytes = 16;

    [Theory(DisplayName = Prefix + "works on regular calls")]
    [MemberData(nameof(ZipkinIntegrationFixture.Variants), MemberType = typeof(ZipkinIntegrationFixture))]
    public async Task Works_on_regular_calls(int byteCount, string propagation)
    {
        var zipkin = await fixture.StartAsync(byteCount, propagation);
        var (traceId, parentId) = (ZipkinIds.TraceId(W3cTraceIdBytes), ZipkinIds.SpanId());

        var response = await zipkin.GetAsync(ZipkinIntegrationConfig.RouteHost, "/", ("traceparent", $"00-{traceId}-{parentId}-01"));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Matches($"00-{traceId}-[0-9a-f]+-01", response.UpstreamHeader("traceparent"));
        var spans = await zipkin.Collector.TraceAsync(traceId, 3);
        var request = Span(spans, "get");
        Assert.Equal(traceId, Text(request, "traceId"));
        Assert.Equal(parentId, Text(request, "parentId"));
        Assert.Equal(traceId, Text(Span(spans, "get (proxy)"), "traceId"));
        Assert.Equal(traceId, Text(Span(spans, "get (balancer try 1)"), "traceId"));
    }

    [Theory(DisplayName = Prefix + "works on non-matched requests")]
    [MemberData(nameof(ZipkinIntegrationFixture.Variants), MemberType = typeof(ZipkinIntegrationFixture))]
    public async Task Works_on_non_matched_requests(int byteCount, string propagation)
    {
        var zipkin = await fixture.StartAsync(byteCount, propagation);
        var (traceId, parentId) = (ZipkinIds.TraceId(W3cTraceIdBytes), ZipkinIds.SpanId());

        var response = await zipkin.GetAsync(null, "/foobar", ("traceparent", $"00-{traceId}-{parentId}-01"));

        Assert.Equal(HttpStatusCode.NotFound, response.Status);
        var spans = await zipkin.Collector.TraceAsync(traceId, 2);
        Assert.Null(Find(spans, "get (balancer try 1)"));
        var request = Span(spans, "get");
        Assert.Equal(traceId, Text(request, "traceId"));
        Assert.Equal(parentId, Text(request, "parentId"));
        Assert.Equal(traceId, Text(Span(spans, "get (proxy)"), "traceId"));
    }
}
