namespace WoodRun.Plugins.Auth.Tests.Support;

public sealed class HmacApiFixture : IAsyncLifetime
{
    public const string BobId = "f0000000-0000-4000-8000-000000000001";
    public const string BuilderId = "f0000000-0000-4000-8000-000000000002";
    public const string BobCredentialId = "f0000000-0000-4000-8000-0000000000c1";

    private HmacGateway? _gateway;

    internal HmacGateway Gateway => _gateway ?? throw new InvalidOperationException("the gateway is not started");

    public async ValueTask InitializeAsync() => _gateway = await HmacGateway.StartAsync($$"""
        {"_format_version":"3.0",
         "consumers":[
           {"id":"{{BobId}}","username":"bob","custom_id":"1234",
            "hmacauth_credentials":[{"id":"{{BobCredentialId}}","username":"bob","secret":"1234","tags":["tag1","tag2"]}]},
           {"id":"{{BuilderId}}","username":"bob-the-buidler",
            "hmacauth_credentials":[{"username":"bob-the-buidler"}]}]}
        """);

    public async ValueTask DisposeAsync()
    {
        if (_gateway is not null)
        {
            await _gateway.DisposeAsync();
        }
    }
}
