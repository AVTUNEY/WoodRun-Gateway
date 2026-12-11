using System.Net;
using WoodRun.Plugins.Observability.Tests.Support;

namespace WoodRun.Plugins.Observability.Tests.Zipkin;

public sealed class ZipkinPreserveDefaultTests(ZipkinIntegrationFixture fixture) : IClassFixture<ZipkinIntegrationFixture>
{
    [Theory(DisplayName = "http integration tests with zipkin server header type with 'preserve' config and no inbound headers uses whatever is set in the plugin's config.default_header_type property")]
    [MemberData(nameof(ZipkinIntegrationFixture.Variants), MemberType = typeof(ZipkinIntegrationFixture))]
    public async Task Uses_the_default_header_type(int byteCount, string propagation)
    {
        var zipkin = await fixture.StartAsync(byteCount, propagation);

        var response = await zipkin.GetAsync(ZipkinIntegrationConfig.RouteHost, "/");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.NotNull(response.UpstreamHeader("b3"));
    }
}
