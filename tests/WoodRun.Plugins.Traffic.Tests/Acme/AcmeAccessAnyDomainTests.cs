using System.Net;
using static WoodRun.Plugins.Traffic.Tests.Acme.AcmeDeclarations;

namespace WoodRun.Plugins.Traffic.Tests.Acme;

public sealed class AcmeAccessAnyDomainTests(AcmeAccessAnyDomainFixture fixture) : IClassFixture<AcmeAccessAnyDomainFixture>
{
    private AcmeGateway Gateway => fixture.Gateway;

    [Fact(DisplayName = "Plugin: acme (handler.access) allow any domain (via admin API) [#off] allow any domain")]
    public async Task Allows_any_domain()
    {
        using var wildcard = await Gateway.GetAsync("/.well-known/acme-challenge/" + DummyId, "a.subdomain." + DoDomain);
        Assert.Equal("isme", (await AcmeAssert.BodyAsync(wildcard, HttpStatusCode.OK)).Trim());

        using var other = await Gateway.GetAsync("/.well-known/acme-challenge/" + DummyId, "asdsubdomain." + DoDomain);
        Assert.Equal("isme", (await AcmeAssert.BodyAsync(other, HttpStatusCode.OK)).Trim());

        using var defaultHost = await Gateway.Proxy.GetAsync("/.well-known/acme-challenge/" + DummyId, TestContext.Current.CancellationToken);
        Assert.Equal("isme", (await AcmeAssert.BodyAsync(defaultHost, HttpStatusCode.OK)).Trim());
    }
}
