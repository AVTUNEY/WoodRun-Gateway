using System.Net;
using WoodRun.Plugins.Observability.Tests.Support;
using static WoodRun.Plugins.Observability.Tests.Support.ZipkinSpanAssertions;

namespace WoodRun.Plugins.Observability.Tests.Zipkin;

public sealed class ZipkinB3SingleHeaderTests(ZipkinIntegrationFixture fixture) : IClassFixture<ZipkinIntegrationFixture>
{
    private const string Prefix = "http integration tests with zipkin server b3 single header propagation ";

    [Theory(DisplayName = Prefix + "works on regular calls")]
    [MemberData(nameof(ZipkinIntegrationFixture.Variants), MemberType = typeof(ZipkinIntegrationFixture))]
    public async Task Works_on_regular_calls(int byteCount, string propagation)
    {
        var zipkin = await fixture.StartAsync(byteCount, propagation);
        var (traceId, spanId, parentId) = (ZipkinIds.TraceId(byteCount), ZipkinIds.SpanId(), ZipkinIds.SpanId());

        var response = await zipkin.GetAsync(ZipkinIntegrationConfig.RouteHost, "/", ("b3", $"{traceId}-{spanId}-1-{parentId}"));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Matches($"{traceId}-[0-9a-f]+-1-[0-9a-f]+", response.UpstreamHeader("b3"));
        var spans = await zipkin.Collector.TraceAsync(traceId, 3);
        AssertSharedSpan(spans, traceId, spanId);
        Assert.Equal(parentId, Text(Span(spans, "get"), "parentId"));
        AssertChild(Span(spans, "get (balancer try 1)"), traceId, spanId);
    }

    [Theory(DisplayName = Prefix + "works without parent_id")]
    [MemberData(nameof(ZipkinIntegrationFixture.Variants), MemberType = typeof(ZipkinIntegrationFixture))]
    public async Task Works_without_parent_id(int byteCount, string propagation)
    {
        var zipkin = await fixture.StartAsync(byteCount, propagation);
        var (traceId, spanId) = (ZipkinIds.TraceId(byteCount), ZipkinIds.SpanId());

        var response = await zipkin.GetAsync(ZipkinIntegrationConfig.RouteHost, "/", ("b3", $"{traceId}-{spanId}-1"));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Matches($"{traceId}-[0-9a-f]+-1-[0-9a-f]+", response.UpstreamHeader("b3"));
        var spans = await zipkin.Collector.TraceAsync(traceId, 3);
        AssertSharedSpan(spans, traceId, spanId);
        AssertChild(Span(spans, "get (balancer try 1)"), traceId, spanId);
    }

    [Theory(DisplayName = Prefix + "works with only trace_id and span_id")]
    [MemberData(nameof(ZipkinIntegrationFixture.Variants), MemberType = typeof(ZipkinIntegrationFixture))]
    public async Task Works_with_only_trace_id_and_span_id(int byteCount, string propagation)
    {
        var zipkin = await fixture.StartAsync(byteCount, propagation);
        var (traceId, spanId) = (ZipkinIds.TraceId(byteCount), ZipkinIds.SpanId());

        var response = await zipkin.GetAsync(ZipkinIntegrationConfig.RouteHost, "/", ("b3", $"{traceId}-{spanId}"), ("x-b3-sampled", "1"));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Matches($"{traceId}-[0-9a-f]+-1-[0-9a-f]+", response.UpstreamHeader("b3"));
        var spans = await zipkin.Collector.TraceAsync(traceId, 3);
        AssertSharedSpan(spans, traceId, spanId);
        AssertChild(Span(spans, "get (balancer try 1)"), traceId, spanId);
    }

    [Theory(DisplayName = Prefix + "works on non-matched requests")]
    [MemberData(nameof(ZipkinIntegrationFixture.Variants), MemberType = typeof(ZipkinIntegrationFixture))]
    public async Task Works_on_non_matched_requests(int byteCount, string propagation)
    {
        var zipkin = await fixture.StartAsync(byteCount, propagation);
        var (traceId, spanId) = (ZipkinIds.TraceId(byteCount), ZipkinIds.SpanId());

        var response = await zipkin.GetAsync(null, "/foobar", ("b3", $"{traceId}-{spanId}-1"));

        Assert.Equal(HttpStatusCode.NotFound, response.Status);
        var spans = await zipkin.Collector.TraceAsync(traceId, 2);
        Assert.Null(Find(spans, "get (balancer try 1)"));
        AssertSharedSpan(spans, traceId, spanId);
    }

    private static void AssertSharedSpan(IReadOnlyList<System.Text.Json.Nodes.JsonObject> spans, string traceId, string spanId)
    {
        var request = Span(spans, "get");
        Assert.Equal(traceId, Text(request, "traceId"));
        Assert.Equal(spanId, Text(request, "id"));
        AssertChild(Span(spans, "get (proxy)"), traceId, spanId);
    }

    private static void AssertChild(System.Text.Json.Nodes.JsonObject span, string traceId, string spanId)
    {
        Assert.Equal(traceId, Text(span, "traceId"));
        Assert.NotEqual(spanId, Text(span, "id"));
        Assert.Equal(spanId, Text(span, "parentId"));
    }
}
