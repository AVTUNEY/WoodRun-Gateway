using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Auth.Tests.OAuth2;

public sealed class OAuth2ApiFixture : IAsyncLifetime
{
    public const string BobId = "b0b00000-0000-4000-8000-0000000000a1";
    public const string CredentialId = "c1000000-0000-4000-8000-0000000000a1";
    public const string ClientId = "bob-client-id";
    public const string HashedCredentialId = "c1000000-0000-4000-8000-0000000000a2";
    public const string PlainCredentialId = "c1000000-0000-4000-8000-0000000000a3";
    public const string TokenId = "70000000-0000-4000-8000-0000000000a1";
    public const string AccessToken = "api-access-token-0000000000000001";
    public const string ServiceId = "5e100000-0000-4000-8000-0000000000a1";

    private OAuth2Gateway? _gateway;

    internal OAuth2Gateway Gateway => _gateway!;

    public async ValueTask InitializeAsync() => _gateway = await OAuth2Gateway.StartAsync(Configuration());

    public async ValueTask DisposeAsync()
    {
        if (_gateway is not null)
        {
            await _gateway.DisposeAsync();
        }
    }

    private static string Configuration()
    {
        var redirect = new JsonArray("http://google.test/");
        var bob = new JsonObject
        {
            ["id"] = BobId,
            ["username"] = "bob",
            ["oauth2_credentials"] = new JsonArray(
                new JsonObject { ["id"] = CredentialId, ["name"] = "test app", ["client_id"] = ClientId, ["redirect_uris"] = redirect.DeepClone() },
                new JsonObject { ["id"] = HashedCredentialId, ["name"] = "Test APP", ["client_secret"] = "test", ["hash_secret"] = true, ["redirect_uris"] = redirect.DeepClone() },
                new JsonObject { ["id"] = PlainCredentialId, ["name"] = "Test APP", ["client_secret"] = "test", ["redirect_uris"] = redirect.DeepClone() }),
        };
        var getTest = new JsonObject
        {
            ["username"] = "get_test",
            ["oauth2_credentials"] = new JsonArray([.. Enumerable.Range(1, 3).Select(index => (JsonNode)new JsonObject { ["name"] = "app" + index, ["redirect_uris"] = redirect.DeepClone() })]),
        };
        var tokens = new JsonArray(
            Token(TokenId, AccessToken),
            Token("70000000-0000-4000-8000-0000000000a2", null),
            Token("70000000-0000-4000-8000-0000000000a3", null));
        var config = new JsonObject
        {
            ["_format_version"] = "3.0",
            ["consumers"] = new JsonArray(bob, getTest, new JsonObject { ["username"] = "sally" }, new JsonObject { ["username"] = "alice" }),
            ["services"] = new JsonArray(new JsonObject { ["id"] = ServiceId, ["host"] = "oauth2_token.test" }),
            ["oauth2_tokens"] = tokens,
        };
        return config.ToJsonString();
    }

    private static JsonObject Token(string id, string? accessToken)
    {
        var token = new JsonObject { ["id"] = id, ["credential"] = CredentialId, ["service"] = ServiceId, ["expires_in"] = 10 };
        if (accessToken is not null)
        {
            token["access_token"] = accessToken;
        }

        return token;
    }
}
