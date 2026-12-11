using System.Net;
using WoodRun.Plugins.Observability.Tests.Support;
using static WoodRun.Plugins.Observability.Tests.Support.ZipkinSpanAssertions;

namespace WoodRun.Plugins.Observability.Tests.Zipkin;

public sealed class ZipkinHttpSpanNameTests
{
    [Fact(DisplayName = "http_span_name configuration http_span_name = 'method_path' includes path to span name")]
    public async Task Includes_the_path_in_the_span_name()
    {
        await using var zipkin = await ZipkinEnvironment.StartAsync(static (endpoint, port) => ZipkinConfigs.Single(
            port,
            ZipkinConfigs.Plugin($$"""{"sample_ratio":1,"http_endpoint":"{{endpoint}}","default_header_type":"b3-single","http_span_name":"method_path"}""")));
        var start = Now();

        var response = await zipkin.GetAsync("http-route", "/", ("x-b3-sampled", "1"), ("zipkin-tags", "foo=bar; baz=qux"));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        var spans = await zipkin.Collector.ServiceTraceAsync(ZipkinConfigs.HttpService, 3, 0);
        Invariants(Span(spans, "get /"), Span(spans, "get / (proxy)"), 32, start, "woodrun");
    }
}
