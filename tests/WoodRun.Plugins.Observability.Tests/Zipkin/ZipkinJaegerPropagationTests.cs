using System.Net;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Observability.Tests.Support;
using static WoodRun.Plugins.Observability.Tests.Support.ZipkinSpanAssertions;

namespace WoodRun.Plugins.Observability.Tests.Zipkin;

public sealed class ZipkinJaegerPropagationTests(ZipkinIntegrationFixture fixture) : IClassFixture<ZipkinIntegrationFixture>
{
    private const string Prefix = "http integration tests with zipkin server jaeger uber-trace-id header propagation ";

    [Theory(DisplayName = Prefix + "works on regular calls")]
    [MemberData(nameof(ZipkinIntegrationFixture.Variants), MemberType = typeof(ZipkinIntegrationFixture))]
    public async Task Works_on_regular_calls(int byteCount, string propagation)
    {
        var zipkin = await fixture.StartAsync(byteCount, propagation);
        var (traceId, spanId, parentId) = (ZipkinIds.TraceId(byteCount), ZipkinIds.SpanId(), ZipkinIds.SpanId());

        var response = await zipkin.GetAsync(ZipkinIntegrationConfig.RouteHost, "/", ("uber-trace-id", $"{traceId}:{spanId}:{parentId}:1"));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Matches($"{ZipkinIds.ToLength(traceId, byteCount * 2)}:[0-9a-f]+:{spanId}:01", response.UpstreamHeader("uber-trace-id"));
        var spans = await zipkin.Collector.TraceAsync(traceId, 3);
        AssertRequest(spans, traceId, spanId, parentId);
        AssertChild(Span(spans, "get (balancer try 1)"), traceId, spanId);
    }

    [Theory(DisplayName = Prefix + "works on non-matched requests")]
    [MemberData(nameof(ZipkinIntegrationFixture.Variants), MemberType = typeof(ZipkinIntegrationFixture))]
    public async Task Works_on_non_matched_requests(int byteCount, string propagation)
    {
        var zipkin = await fixture.StartAsync(byteCount, propagation);
        var (traceId, spanId, parentId) = (ZipkinIds.TraceId(byteCount), ZipkinIds.SpanId(), ZipkinIds.SpanId());

        var response = await zipkin.GetAsync(null, "/foobar", ("uber-trace-id", $"{traceId}:{spanId}:{parentId}:1"));

        Assert.Equal(HttpStatusCode.NotFound, response.Status);
        var spans = await zipkin.Collector.TraceAsync(traceId, 2);
        Assert.Null(Find(spans, "get (balancer try 1)"));
        AssertRequest(spans, traceId, spanId, parentId);
    }

    private static void AssertRequest(IReadOnlyList<JsonObject> spans, string traceId, string spanId, string parentId)
    {
        var request = Span(spans, "get");
        Assert.Equal(traceId, Text(request, "traceId"));
        Assert.Equal(spanId, Text(request, "id"));
        Assert.Equal(parentId, Text(request, "parentId"));
        AssertChild(Span(spans, "get (proxy)"), traceId, spanId);
    }

    private static void AssertChild(JsonObject span, string traceId, string spanId)
    {
        Assert.Equal(traceId, Text(span, "traceId"));
        Assert.NotEqual(spanId, Text(span, "id"));
        Assert.Equal(spanId, Text(span, "parentId"));
    }
}
