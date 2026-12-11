using System.Net;
using WoodRun.Plugins.Observability.Tests.Support;

namespace WoodRun.Plugins.Observability.Tests.Zipkin;

public sealed class ZipkinTraceIdHeaderTests
{
    [Fact(DisplayName = "http_response_header_for_traceid configuration custom traceid header included in response headers")]
    public async Task Adds_the_trace_id_response_header()
    {
        await using var zipkin = await ZipkinEnvironment.StartAsync(static (endpoint, port) => ZipkinConfigs.Single(
            port,
            ZipkinConfigs.Plugin($$"""{"sample_ratio":1,"http_endpoint":"{{endpoint}}","default_header_type":"b3-single","http_span_name":"method_path","http_response_header_for_traceid":"X-B3-TraceId"}""")));

        var response = await zipkin.GetAsync("http-route", "/");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.True(response.Headers.TryGetValues("X-B3-TraceId", out var values));
        Assert.Matches("^[a-f0-9]{32}$", Assert.Single(values));
    }
}
