using static WoodRun.Plugins.Traffic.Tests.Acme.AcmeDeclarations;

namespace WoodRun.Plugins.Traffic.Tests.Acme;

public class AcmeAccessFixture : IAsyncLifetime
{
    private AcmeGateway? _gateway;

    internal AcmeGateway Gateway => _gateway!;

    protected virtual string AcmeConfig =>
        $$"""{"account_email":"test@test.com","api_uri":"https://api.acme.org","storage":"shm","domains":["{{DoDomain}}","*.subdomain.{{DoDomain}}"]}""";

    public async ValueTask InitializeAsync()
    {
        _gateway = await AcmeGateway.StartAsync(Declaration());
        _gateway.Shm.Set(DummyId + "#http-01", "isme", null);
        await AfterStartAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (_gateway is not null)
        {
            await _gateway.DisposeAsync();
        }

        GC.SuppressFinalize(this);
    }

    protected virtual string Declaration() => Gateway(AcmeConfig, keyAuth: true);

    protected virtual Task AfterStartAsync() => Task.CompletedTask;
}
