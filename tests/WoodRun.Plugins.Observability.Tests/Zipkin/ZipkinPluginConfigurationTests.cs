using System.Net;
using WoodRun.Plugins.Observability.Tests.Support;
using static WoodRun.Plugins.Observability.Tests.Support.ZipkinSpanAssertions;

namespace WoodRun.Plugins.Observability.Tests.Zipkin;

public sealed class ZipkinPluginConfigurationTests
{
    [Fact(DisplayName = "plugin configuration #generates traces when several plugins exist and one of them has sample_ratio = 0 but not the other")]
    public async Task Generates_traces_when_one_plugin_samples()
    {
        await using var zipkin = await ZipkinEnvironment.StartAsync(Config);
        var start = Now();

        var response = await zipkin.GetAsync("http-route", "/", ("x-b3-sampled", "1"), ("zipkin-tags", "foo=bar; baz=qux"));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        var spans = await zipkin.Collector.ServiceTraceAsync(ZipkinConfigs.HttpService, 3, 0);
        Invariants(Span(spans, "get"), Span(spans, "get (proxy)"), 32, start, "woodrun");
    }

    private static string Config(string endpoint, int upstreamPort)
    {
        var sampled = ZipkinConfigs.Plugin($$"""{"sample_ratio":1,"http_endpoint":"{{endpoint}}","default_header_type":"b3-single"}""");
        var unsampled = ZipkinConfigs.Plugin($$"""{"sample_ratio":0,"http_endpoint":"{{endpoint}}","default_header_type":"b3-single"}""");
        return ZipkinConfigs.Document(
            [ZipkinConfigs.Service(ZipkinConfigs.HttpService, ZipkinConfigs.HttpUrl(upstreamPort), ZipkinConfigs.Route("http-route-main", "http-route", "\"preserve_host\":true,"), ZipkinConfigs.Route("http-route-sampled", "http-route", "", sampled))],
            [unsampled]);
    }
}
