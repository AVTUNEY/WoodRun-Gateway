using System.Net;
using static WoodRun.Plugins.Traffic.Tests.Acme.AcmeDeclarations;

namespace WoodRun.Plugins.Traffic.Tests.Acme;

public sealed class AcmeRedisAccessTests(AcmeRedisAccessFixture fixture) : IClassFixture<AcmeRedisAccessFixture>
{
    private const string ChallengePath = "/.well-known/acme-challenge/" + DummyId;

    private AcmeGateway Gateway => fixture.Gateway;

    [Fact(DisplayName = "Plugin: acme (handler.access) [#off] serve http challenge in the default namespace")]
    public async Task Serves_default_namespace()
    {
        using var response = await Gateway.GetAsync(ChallengePath, AcmeRedisAccessFixture.Domain);

        Assert.Equal("default\n", await AcmeAssert.BodyAsync(response, HttpStatusCode.OK));
    }

    [Fact(DisplayName = "Plugin: acme (handler.access) [#off] serve http challenge in the specified namespace")]
    public async Task Serves_specified_namespace()
    {
        using (var reloaded = await Gateway.ReloadAsync(fixture.Declaration(AcmeRedisAccessFixture.Namespace)))
        {
            Assert.Equal(HttpStatusCode.Created, reloaded.StatusCode);
        }

        try
        {
            using var response = await Gateway.GetAsync(ChallengePath, AcmeRedisAccessFixture.Domain);
            Assert.Equal(AcmeRedisAccessFixture.Namespace + "\n", await AcmeAssert.BodyAsync(response, HttpStatusCode.OK));
        }
        finally
        {
            using var restored = await Gateway.ReloadAsync(fixture.Declaration(""));
            Assert.Equal(HttpStatusCode.Created, restored.StatusCode);
        }
    }
}
