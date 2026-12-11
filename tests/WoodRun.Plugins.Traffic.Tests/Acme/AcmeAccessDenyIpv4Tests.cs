using System.Net;
using static WoodRun.Plugins.Traffic.Tests.Acme.AcmeDeclarations;

namespace WoodRun.Plugins.Traffic.Tests.Acme;

public sealed class AcmeAccessDenyIpv4Tests(AcmeAccessDenyIpv4Fixture fixture) : IClassFixture<AcmeAccessDenyIpv4Fixture>
{
    private AcmeGateway Gateway => fixture.Gateway;

    [Fact(DisplayName = "Plugin: acme (handler.access) deny IPv4 [#off] terminates validation path")]
    public async Task Terminates_validation_path()
    {
        using var missing = await Gateway.GetAsync("/.well-known/acme-challenge/yay", DoDomain);
        Assert.Contains("Not found", await AcmeAssert.BodyAsync(missing, HttpStatusCode.NotFound), StringComparison.Ordinal);

        using var found = await Gateway.GetAsync("/.well-known/acme-challenge/" + DummyId, DoDomain);
        Assert.Equal("isme\n", await AcmeAssert.BodyAsync(found, HttpStatusCode.OK));
    }

    [Fact(DisplayName = "Plugin: acme (handler.access) deny IPv4 [#off] doesn't terminate validation path with host is an ipv4")]
    public async Task Ignores_ipv4_hosts()
    {
        using var response = await Gateway.GetAsync("/.well-known/acme-challenge/yay", Ipv4Domain);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
