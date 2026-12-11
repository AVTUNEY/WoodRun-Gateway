using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Auth.Tests.OAuth2;

internal static class OAuth2Declarative
{
    public const string BobId = "b0b00000-0000-4000-8000-000000000001";
    public const string AnonymousId = "a0000000-0000-4000-8000-000000000002";
    public const string MissingAnonymousId = "deadbeef-0000-4000-8000-000000000003";
    public const string ProvisionKey = "provision123";

    private static readonly string[] _threeScopes = ["email", "profile", "user.email"];

    public static string ServiceId(string name) => $"5e000000-0000-4000-8000-{Suffix(name)}";

    public static string RouteId(string name) => $"40000000-0000-4000-8000-{Suffix(name)}";

    public static string PluginId(string name) => $"91000000-0000-4000-8000-{Suffix(name)}";

    public static string CredentialId(string clientId) => $"c0000000-0000-4000-8000-{Suffix(clientId)}";

    public static JsonObject Credential(string clientId, string secret, string name, JsonNode? redirectUris, bool hash = false, string? clientType = null)
    {
        var credential = new JsonObject
        {
            ["id"] = CredentialId(clientId),
            ["client_id"] = clientId,
            ["client_secret"] = secret,
            ["hash_secret"] = hash,
            ["name"] = name,
            ["redirect_uris"] = redirectUris,
        };
        if (clientType is not null)
        {
            credential["client_type"] = clientType;
        }

        return credential;
    }

    public static JsonArray StandardCredentials() =>
    [
        Credential("clientid123", "secret123", "testapp", Uris("http://google.test/callback"), hash: true),
        Credential("clientid789", "secret789", "testapp2", Uris("http://google.test/callback?foo=bar&code=123")),
        Credential("clientid333", "secret333", "testapp3", Uris("http://google.test/callback"), hash: true),
        Credential("clientid456", "secret456", "testapp3", Uris("http://one.test/one/", "http://two.test/two")),
        Credential("clientid1011", "secret1011", "testapp31", Uris("http://google.test/callback"), hash: true),
        Credential("clientid10112", "secret10112", "testapp311", null),
        Credential("clientid11211", "secret11211", "testapp50", Uris("http://google.test/callback"), clientType: "public"),
    ];

    public static JsonObject PluginConfig(JsonObject? overrides = null)
    {
        var config = new JsonObject
        {
            ["scopes"] = new JsonArray("email", "profile"),
            ["enable_authorization_code"] = true,
            ["mandatory_scope"] = true,
            ["provision_key"] = ProvisionKey,
            ["token_expiration"] = 5,
            ["enable_implicit_grant"] = true,
        };
        foreach (var (name, value) in overrides ?? [])
        {
            config[name] = value?.DeepClone();
        }

        return config;
    }

    public static JsonObject WithThreeScopes(JsonObject? extra = null)
    {
        var overrides = new JsonObject { ["scopes"] = Uris(_threeScopes) };
        foreach (var (name, value) in extra ?? [])
        {
            overrides[name] = value?.DeepClone();
        }

        return overrides;
    }

    public static JsonObject Service(string name, int upstreamPort, JsonObject route, params JsonObject[] plugins)
    {
        route["id"] = RouteId(name);
        route["protocols"] = new JsonArray("http", "https");
        route["plugins"] = new JsonArray([.. plugins]);
        return new JsonObject
        {
            ["id"] = ServiceId(name),
            ["name"] = "service-" + name,
            ["url"] = $"http://127.0.0.1:{upstreamPort}",
            ["routes"] = new JsonArray(route),
        };
    }

    public static JsonObject HostRoute(string host) => new() { ["hosts"] = new JsonArray(host) };

    public static JsonObject OAuth2Plugin(string name, JsonObject? overrides = null) =>
        new() { ["id"] = PluginId(name), ["name"] = "oauth2", ["config"] = PluginConfig(overrides) };

    public static JsonObject Token(string clientId, string accessToken, string? serviceName, double expiresIn = 3600, string? scope = "email", double? createdAt = null, string? refreshToken = null, string? userId = "userid123")
    {
        var token = new JsonObject { ["credential"] = CredentialId(clientId), ["access_token"] = accessToken, ["expires_in"] = expiresIn, ["scope"] = scope, ["authenticated_userid"] = userId };
        if (serviceName is not null)
        {
            token["service"] = ServiceId(serviceName);
        }

        if (createdAt is not null)
        {
            token["created_at"] = createdAt;
        }

        if (refreshToken is not null)
        {
            token["refresh_token"] = refreshToken;
        }

        return token;
    }

    public static JsonObject Code(string clientId, string code, string? serviceName, string pluginName, string? challenge = null)
    {
        var entity = new JsonObject
        {
            ["credential"] = CredentialId(clientId),
            ["code"] = code,
            ["plugin"] = PluginId(pluginName),
            ["authenticated_userid"] = "userid123",
            ["scope"] = "email",
        };
        if (serviceName is not null)
        {
            entity["service"] = ServiceId(serviceName);
        }

        if (challenge is not null)
        {
            entity["challenge"] = challenge;
            entity["challenge_method"] = "S256";
        }

        return entity;
    }

    public static string Config(JsonArray services, JsonArray credentials, JsonArray tokens, JsonArray? extraConsumers = null, JsonArray? plugins = null, JsonArray? codes = null)
    {
        var bob = new JsonObject { ["id"] = BobId, ["username"] = "bob", ["oauth2_credentials"] = credentials };
        var consumers = new JsonArray(bob, new JsonObject { ["id"] = AnonymousId, ["username"] = "no-body" });
        foreach (var consumer in extraConsumers ?? [])
        {
            consumers.Add(consumer!.DeepClone());
        }

        var config = new JsonObject
        {
            ["_format_version"] = "3.0",
            ["consumers"] = consumers,
            ["services"] = services,
            ["oauth2_tokens"] = tokens,
            ["oauth2_authorization_codes"] = codes ?? [],
            ["plugins"] = plugins ?? [],
        };
        return config.ToJsonString();
    }

    public static JsonArray Uris(params string[] uris) => new([.. uris.Select(static uri => (JsonNode)uri)]);

    private static string Suffix(string name) => Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(name)))[..12];
}
