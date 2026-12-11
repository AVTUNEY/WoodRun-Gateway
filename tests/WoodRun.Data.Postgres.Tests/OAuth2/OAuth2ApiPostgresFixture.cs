namespace WoodRun.Data.Postgres.Tests.OAuth2;

public sealed class OAuth2ApiPostgresFixture(PostgresServer server) : IAsyncLifetime
{
    private OAuth2PostgresGateway? _gateway;

    public string BobId { get; private set; } = "";

    public string ServiceId { get; private set; } = "";

    internal OAuth2PostgresGateway Gateway => _gateway!;

    public async ValueTask InitializeAsync()
    {
        _gateway = await OAuth2PostgresGateway.StartAsync(server);
        ServiceId = (await Gateway.CreateAsync("/services", new() { ["host"] = "oauth2_token.test" }))["id"]!.GetValue<string>();
        BobId = (await Gateway.CreateAsync("/consumers", new() { ["username"] = "bob" }))["id"]!.GetValue<string>();
        await Gateway.CreateAsync("/consumers", new() { ["username"] = "sally" });
        await Gateway.CreateAsync("/consumers", new() { ["username"] = "alice" });
    }

    public async ValueTask DisposeAsync()
    {
        if (_gateway is not null)
        {
            await _gateway.DisposeAsync();
        }
    }
}
