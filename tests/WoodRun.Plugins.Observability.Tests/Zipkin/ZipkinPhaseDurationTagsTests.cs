using System.Net;
using WoodRun.Plugins.Observability.Tests.Support;
using static WoodRun.Plugins.Observability.Tests.Support.ZipkinSpanAssertions;

namespace WoodRun.Plugins.Observability.Tests.Zipkin;

public sealed class ZipkinPhaseDurationTagsTests
{
    private const string Prefix = "phase_duration_flavor = 'tags' configuration ";
    private const int TraceIdLength = 32;

    [Fact(DisplayName = Prefix + "generates spans, tags and annotations for regular requests")]
    public async Task Tags_regular_requests()
    {
        await using var zipkin = await ZipkinIntegration.StartAsync(ZipkinIntegrationConfig.DurationTags);
        var start = Now();

        var response = await zipkin.GetAsync(ZipkinIntegrationConfig.RouteHost, "/", ("x-b3-sampled", "1"), ("zipkin-tags", "foo=bar; baz=qux"));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        var spans = await zipkin.Collector.ServiceTraceAsync(ZipkinConfigs.HttpService, 3, 0);
        Invariants(Span(spans, "get"), Span(spans, "get (proxy)"), TraceIdLength, start, "woodrun", "tags");
    }

    [Fact(DisplayName = Prefix + "generates spans, tags and annotations for regular requests (#grpc)")]
    public async Task Tags_grpc_requests()
    {
        await using var zipkin = await ZipkinIntegration.StartAsync(ZipkinIntegrationConfig.DurationTags);
        var start = Now();

        Assert.Equal("0", await ZipkinRequests.GrpcAsync(zipkin.Gateway.Grpc, ZipkinIntegrationConfig.GrpcHost, ("x-b3-sampled", "1")));

        var spans = await zipkin.Collector.ServiceTraceAsync(ZipkinIntegrationConfig.GrpcService, 3, 0);
        Invariants(Span(spans, "post"), Span(spans, "post (proxy)"), TraceIdLength, start, "woodrun", "tags");
    }

    [Fact(DisplayName = Prefix + "generates spans, tags and annotations for regular #stream requests")]
    public async Task Tags_stream_requests()
    {
        await using var zipkin = await ZipkinIntegration.StartAsync(ZipkinIntegrationConfig.DurationTags);

        Assert.Equal("hello\n", await ZipkinRequests.StreamExchangeAsync(zipkin.Gateway.Stream, "hello\n"));

        var spans = await zipkin.Collector.ServiceTraceAsync(ZipkinIntegrationConfig.TcpService, 3, 0);
        var request = Span(spans, "stream");
        var proxy = Span(spans, "stream (proxy)");
        Assert.Equal(Text(request, "id"), Text(proxy, "parentId"));
        Assert.True(Number(proxy["tags"], "woodrun.preread.duration_ms") >= 0);
    }
}
