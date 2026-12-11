using System.Net;
using static WoodRun.Plugins.Traffic.Tests.Acme.AcmeDeclarations;

namespace WoodRun.Plugins.Traffic.Tests.Acme;

public sealed class AcmeAccessTests(AcmeAccessFixture fixture) : IClassFixture<AcmeAccessFixture>
{
    private AcmeGateway Gateway => fixture.Gateway;

    [Fact(DisplayName = "Plugin: acme (handler.access) [#off] terminates validation path")]
    public async Task Terminates_validation_path()
    {
        using var missing = await Gateway.GetAsync("/.well-known/acme-challenge/yay", DoDomain);
        Assert.Contains("Not found", await AcmeAssert.BodyAsync(missing, HttpStatusCode.NotFound), StringComparison.Ordinal);

        using var found = await Gateway.GetAsync("/.well-known/acme-challenge/" + DummyId, DoDomain);
        Assert.Equal("isme\n", await AcmeAssert.BodyAsync(found, HttpStatusCode.OK));
    }

    [Fact(DisplayName = "Plugin: acme (handler.access) [#off] doesn't terminate validation path with host not in whitelist")]
    public async Task Ignores_hosts_outside_whitelist()
    {
        using var response = await Gateway.GetAsync("/.well-known/acme-challenge/yay", SkipDomain);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact(DisplayName = "Plugin: acme (handler.access) [#off] dots in wildcard in domain is escaped correctly")]
    public async Task Escapes_dots_in_wildcards()
    {
        using var matched = await Gateway.GetAsync("/.well-known/acme-challenge/" + DummyId, "a.subdomain." + DoDomain);
        Assert.Equal("isme", (await AcmeAssert.BodyAsync(matched, HttpStatusCode.OK)).Trim());

        using var unmatched = await Gateway.GetAsync("/.well-known/acme-challenge/" + DummyId, "asdsubdomain." + DoDomain);
        Assert.Equal(HttpStatusCode.Unauthorized, unmatched.StatusCode);
    }

    [Fact(DisplayName = "Plugin: acme (handler.access) [#off] sanity token x always answers 404 Not found")]
    public async Task Answers_sanity_token()
    {
        using var response = await Gateway.GetAsync("/.well-known/acme-challenge/x", DoDomain);

        Assert.Equal("Not found\n", await AcmeAssert.BodyAsync(response, HttpStatusCode.NotFound));
    }

    [Fact(DisplayName = "Plugin: acme (handler.access) [#off] serves default cert", Skip = "pending in the reference spec: the test has no body")]
    public void Serves_default_certificate()
    {
    }
}
