using System.Text.Json.Nodes;

namespace WoodRun.Data.Postgres.Tests.OAuth2;

public sealed class OAuth2PostgresAccessFixture(PostgresServer server) : IAsyncLifetime
{
    private static readonly string[] _threeScopes = ["email", "profile", "user.email"];

    private OAuth2PostgresEcho? _upstream;
    private OAuth2PostgresGateway? _gateway;

    public string BobId { get; private set; } = "";

    public string Client1Id { get; private set; } = "";

    internal OAuth2PostgresGateway Gateway => _gateway!;

    internal OAuth2PostgresFlows Flows => new(Gateway);

    public async ValueTask InitializeAsync()
    {
        _upstream = await OAuth2PostgresEcho.StartAsync();
        _gateway = await OAuth2PostgresGateway.StartAsync(server);
        BobId = (await Gateway.CreateAsync("/consumers", new() { ["username"] = "bob" }))["id"]!.GetValue<string>();
        await Gateway.CreateAsync("/consumers", new() { ["username"] = "no-body" });
        await CreateCredentialsAsync();
        await CreateRoutesAsync();
        await Gateway.WaitForRouteAsync("oauth2_21.test");
    }

    public async ValueTask DisposeAsync()
    {
        if (_gateway is not null)
        {
            await _gateway.DisposeAsync();
        }

        if (_upstream is not null)
        {
            await _upstream.DisposeAsync();
        }
    }

    private async Task CreateCredentialsAsync()
    {
        Client1Id = (await CredentialAsync("clientid123", "secret123", "testapp", Uris("http://google.test/callback"), hash: true))["id"]!.GetValue<string>();
        await CredentialAsync("clientid789", "secret789", "testapp2", Uris("http://google.test/callback?foo=bar&code=123"));
        await CredentialAsync("clientid333", "secret333", "testapp3", Uris("http://google.test/callback"), hash: true);
        await CredentialAsync("clientid456", "secret456", "testapp3", Uris("http://one.test/one/", "http://two.test/two"));
        await CredentialAsync("clientid1011", "secret1011", "testapp31", Uris("http://google.test/callback"), hash: true);
        await CredentialAsync("clientid10112", "secret10112", "testapp311", null);
        await CredentialAsync("clientid11211", "secret11211", "testapp50", Uris("http://google.test/callback"), clientType: "public");
    }

    private Task<JsonObject> CredentialAsync(string clientId, string secret, string name, JsonArray? redirectUris, bool hash = false, string clientType = "confidential") =>
        Gateway.CreateAsync("/consumers/bob/oauth2", new()
        {
            ["client_id"] = clientId,
            ["client_secret"] = secret,
            ["hash_secret"] = hash,
            ["name"] = name,
            ["redirect_uris"] = redirectUris,
            ["client_type"] = clientType,
        });

    private async Task CreateRoutesAsync()
    {
        await RouteAsync("oauth2.test", Three());
        await RouteAsync(null, [], "/somepath");
        await RouteAsync("oauth2_3.test", new() { ["hide_credentials"] = true });
        await RouteAsync("oauth2_4.test", new() { ["enable_client_credentials"] = true, ["enable_authorization_code"] = false });
        await RouteAsync("oauth2_5.test", new() { ["enable_password_grant"] = true, ["enable_authorization_code"] = false, ["realm"] = "test-oauth2" });
        await RouteAsync("oauth2_6.test", Three(new() { ["accept_http_if_already_terminated"] = true }));
        await RouteAsync("oauth2_8.test", Three(new() { ["global_credentials"] = true }));
        await RouteAsync("oauth2_11.test", Three(new() { ["global_credentials"] = true, ["token_expiration"] = 7, ["auth_header_name"] = "custom_header_name" }));
        await RouteAsync("oauth2_13.test", Three(new() { ["global_credentials"] = true, ["reuse_refresh_token"] = true }));
        await RouteAsync("oauth2_14.test", Three(new() { ["global_credentials"] = true, ["pkce"] = "none" }));
        await RouteAsync("oauth2_15.test", Three(new() { ["global_credentials"] = true, ["pkce"] = "strict" }));
        await RouteAsync("oauth2_16.test", Three(new() { ["global_credentials"] = true, ["pkce"] = "lax" }));
        await RouteAsync("oauth2_17.test", Three(new() { ["global_credentials"] = true }));
        await RouteAsync("oauth2_18.test", new() { ["scopes"] = Uris("scope18"), ["global_credentials"] = true });
        await RouteAsync("oauth2_19.test", new() { ["scopes"] = Uris("scope19"), ["global_credentials"] = true });
        await RouteAsync("oauth2_20.test", new() { ["scopes"] = Uris("scope20"), ["global_credentials"] = true });
        await RouteAsync("oauth2_21.test", new() { ["scopes"] = Uris("scope20", "scope21"), ["global_credentials"] = true });
    }

    private async Task RouteAsync(string? host, JsonObject overrides, string? path = null)
    {
        var service = await Gateway.CreateAsync("/services", new() { ["url"] = $"http://127.0.0.1:{_upstream!.Port}" });
        var routeBody = new JsonObject { ["protocols"] = Uris("http", "https") };
        routeBody[host is null ? "paths" : "hosts"] = Uris(host ?? path!);
        var route = await Gateway.CreateAsync($"/services/{service["id"]}/routes", routeBody);
        var config = new JsonObject
        {
            ["scopes"] = Uris("email", "profile"),
            ["enable_authorization_code"] = true,
            ["mandatory_scope"] = true,
            ["provision_key"] = "provision123",
            ["token_expiration"] = 5,
            ["enable_implicit_grant"] = true,
        };
        foreach (var (name, value) in overrides)
        {
            config[name] = value?.DeepClone();
        }

        await Gateway.CreateAsync($"/routes/{route["id"]}/plugins", new() { ["name"] = "oauth2", ["config"] = config });
    }

    private static JsonObject Three(JsonObject? extra = null)
    {
        var config = new JsonObject { ["scopes"] = Uris(_threeScopes) };
        foreach (var (name, value) in extra ?? [])
        {
            config[name] = value?.DeepClone();
        }

        return config;
    }

    private static JsonArray Uris(params string[] values) => new([.. values.Select(static value => (JsonNode)value)]);
}
