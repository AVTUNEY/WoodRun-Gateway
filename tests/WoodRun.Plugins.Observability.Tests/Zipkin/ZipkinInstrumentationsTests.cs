using System.Net;
using WoodRun.Plugins.Observability.Tests.Support;
using static WoodRun.Plugins.Observability.Tests.Support.ZipkinSpanAssertions;

namespace WoodRun.Plugins.Observability.Tests.Zipkin;

public sealed class ZipkinInstrumentationsTests
{
    [Fact(DisplayName = "Integration tests with instrumentations enabled generates spans for regular requests")]
    public async Task Generates_spans_for_regular_requests()
    {
        var settings = new Dictionary<string, string> { ["tracing_instrumentations"] = "all", ["tracing_sampling_rate"] = "1" };
        await using var zipkin = await ZipkinEnvironment.StartAsync(
            static (endpoint, port) => ZipkinConfigs.Single(port, ZipkinConfigs.Plugin($$"""{"sample_ratio":0,"http_endpoint":"{{endpoint}}","default_header_type":"b3-single"}""")),
            settings);
        var start = Now();

        var response = await zipkin.GetAsync("http-route", "/", ("x-b3-sampled", "1"), ("zipkin-tags", "foo=bar; baz=qux"));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        var spans = await zipkin.Collector.ServiceTraceAsync(ZipkinConfigs.HttpService, 3, 0);
        Invariants(Span(spans, "get"), Span(spans, "get (proxy)"), 32, start, "woodrun");
    }
}
