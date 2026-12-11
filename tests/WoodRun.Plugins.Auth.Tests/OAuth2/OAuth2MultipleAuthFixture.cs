using System.Text.Json.Nodes;
using static WoodRun.Plugins.Auth.Tests.OAuth2.OAuth2Declarative;

namespace WoodRun.Plugins.Auth.Tests.OAuth2;

public sealed class OAuth2MultipleAuthFixture : IAsyncLifetime
{
    public const string AnonymousConsumerId = "a1000000-0000-4000-8000-000000000001";
    public const string MickeyId = "a1000000-0000-4000-8000-000000000002";
    public const string AladdinId = "a1000000-0000-4000-8000-000000000003";
    public const string KeyAuthId = "a1000000-0000-4000-8000-000000000004";
    public const string JwtKey = "mickey-jwt-key";
    public const string JwtSecret = "mickey-jwt-secret";
    public const string AndToken = "token-logical-and-000000000000001";
    public const string OrToken = "token-logical-or-0000000000000002";

    private OAuth2EchoUpstream? _upstream;
    private OAuth2Gateway? _gateway;

    internal OAuth2Gateway Gateway => _gateway!;

    public async ValueTask InitializeAsync()
    {
        _upstream = await OAuth2EchoUpstream.StartAsync();
        _gateway = await OAuth2Gateway.StartAsync(Configuration(_upstream.Port));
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

    private static string Configuration(int port)
    {
        var three = WithThreeScopes();
        var orConfig = WithThreeScopes(new JsonObject { ["anonymous"] = AnonymousConsumerId });
        var jwtConfig = WithThreeScopes(new JsonObject { ["anonymous"] = AnonymousConsumerId, ["realm"] = "test-oauth2" });
        var and = Service("logical-and", port, HostRoute("logical-and.test"), OAuth2Plugin("logical-and", three), Plugin("key-auth", null));
        var or = Service("logical-or", port, HostRoute("logical-or.test"), OAuth2Plugin("logical-or", orConfig), Plugin("key-auth", AnonymousConsumerId));
        var jwtRoute = HostRoute("logical-or-jwt.test");
        jwtRoute["id"] = RouteId("logical-or-jwt");
        jwtRoute["protocols"] = new JsonArray("http", "https");
        jwtRoute["plugins"] = new JsonArray(OAuth2Plugin("logical-or-jwt", jwtConfig), Plugin("jwt", AnonymousConsumerId));
        or["routes"]!.AsArray().Add(jwtRoute);
        var config = new JsonObject
        {
            ["_format_version"] = "3.0",
            ["consumers"] = Consumers(),
            ["services"] = new JsonArray(and, or),
            ["oauth2_tokens"] = new JsonArray(Token("clientid4567", AndToken, "logical-and"), Token("clientid4567", OrToken, "logical-or")),
        };
        return config.ToJsonString();
    }

    private static JsonArray Consumers()
    {
        var mickey = new JsonObject
        {
            ["id"] = MickeyId,
            ["username"] = "Mickey",
            ["keyauth_credentials"] = new JsonArray(new JsonObject { ["id"] = KeyAuthId, ["key"] = "Mouse" }),
            ["jwt_secrets"] = new JsonArray(new JsonObject { ["key"] = JwtKey, ["secret"] = JwtSecret }),
        };
        var aladdin = new JsonObject
        {
            ["id"] = AladdinId,
            ["username"] = "Aladdin",
            ["oauth2_credentials"] = new JsonArray(Credential("clientid4567", "secret4567", "testapp", Uris("http://google.test/callback"))),
        };
        return [new JsonObject { ["id"] = AnonymousConsumerId, ["username"] = "Anonymous" }, mickey, aladdin];
    }

    private static JsonObject Plugin(string name, string? anonymous)
    {
        var config = new JsonObject();
        if (anonymous is not null)
        {
            config["anonymous"] = anonymous;
        }

        return new JsonObject { ["name"] = name, ["config"] = config };
    }
}
