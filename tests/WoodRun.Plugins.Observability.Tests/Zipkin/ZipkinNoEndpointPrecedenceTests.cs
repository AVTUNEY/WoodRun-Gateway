using System.Net;
using WoodRun.Plugins.Observability.Tests.Support;

namespace WoodRun.Plugins.Observability.Tests.Zipkin;

public sealed class ZipkinNoEndpointPrecedenceTests
{
    private const string Prefix = "global plugin doesn't overwrites ";

    [Fact(DisplayName = Prefix + "service-specific plugin")]
    public async Task Service_plugin_overrides_global_plugin()
    {
        await using var zipkin = await ZipkinEnvironment.StartAsync(Config);

        var response = await zipkin.GetAsync("http-service-with-plugin", "/");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Null(response.UpstreamHeader("b3"));
        Assert.Matches("00-[0-9a-f]+-[0-9a-f]+-00", response.UpstreamHeader("traceparent"));
    }

    [Fact(DisplayName = Prefix + "route-specific plugin")]
    public async Task Route_plugin_overrides_service_and_global_plugins()
    {
        await using var zipkin = await ZipkinEnvironment.StartAsync(Config);

        var response = await zipkin.GetAsync("http-route-with-plugin", "/");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Null(response.UpstreamHeader("b3"));
        Assert.NotNull(response.UpstreamHeader("x-b3-traceid"));
        Assert.Equal("0", response.UpstreamHeader("x-b3-sampled"));
    }

    private static string Config(string endpoint, int upstreamPort)
    {
        var routePlugin = ZipkinConfigs.Plugin("""{"sample_ratio":0,"header_type":"b3","default_header_type":"b3"}""");
        var servicePlugin = ZipkinConfigs.Plugin("""{"sample_ratio":0,"header_type":"w3c","default_header_type":"w3c"}""");
        var service = $$"""
            {"name":"{{ZipkinConfigs.HttpService}}","url":"{{ZipkinConfigs.HttpUrl(upstreamPort)}}","plugins":[{{servicePlugin}}],
             "routes":[{{ZipkinConfigs.Route("route-with-plugin", "http-route-with-plugin", "", routePlugin)}},{{ZipkinConfigs.Route("service-with-plugin", "http-service-with-plugin")}}]}
            """;
        return ZipkinConfigs.Document([service], [ZipkinConfigs.Plugin("""{"sample_ratio":1,"header_type":"b3-single","default_header_type":"b3-single"}""")]);
    }
}
