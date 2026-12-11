using System.Net;
using static WoodRun.Plugins.Traffic.Tests.Acme.AcmeDeclarations;

namespace WoodRun.Plugins.Traffic.Tests.Acme;

public sealed class AcmeAccessAnyDomainFixture : AcmeAccessFixture
{
    protected override string AcmeConfig =>
        """{"account_email":"test@test.com","api_uri":"https://api.acme.org","storage":"shm","allow_any_domain":true}""";

    protected override string Declaration() => WithoutAcme(keyAuth: true);

    protected override async Task AfterStartAsync()
    {
        using var reloaded = await Gateway.ReloadAsync(Gateway(AcmeConfig, keyAuth: true));
        Assert.Equal(HttpStatusCode.Created, reloaded.StatusCode);
    }
}
