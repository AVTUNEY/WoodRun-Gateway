using System.Text.Json.Nodes;
using static WoodRun.Plugins.Auth.Tests.OAuth2.OAuth2Declarative;

namespace WoodRun.Plugins.Auth.Tests.OAuth2;

public sealed class OAuth2AccessFixture : IAsyncLifetime
{
    public const string Token1 = "token-service-one-000000000000001";
    public const string Token3 = "token-service-three-0000000000003";
    public const string Token11 = "token-service-eleven-00000000011";
    public const string Token12 = "token-service-twelve-00000000012";
    public const string GlobalToken = "token-global-000000000000000000008";
    public const string ExpiredToken = "token-expired-0000000000000000001";
    public const string Token7 = "token-service-seven-0000000000007";
    public const string Token8 = "token-global-plugin-eight-0000008";
    public const string RefreshToken1 = "refresh-service-one-0000000000001";
    public const string RefreshScope18 = "refresh-scope-eighteen-000000018";
    public const string RefreshPublic = "refresh-public-client-00000011211";
    public const string Refresh333 = "refresh-client-333-00000000000333";
    public const string Code1 = "code-service-one-00000000000000001";
    public const string Code333 = "code-client-333-00000000000000333";
    public const string PkceCode = "code-public-pkce-0000000000000011";
    public const string MismatchCode = "code-public-abc123-00000000000012";
    public const string StrictCode = "code-strict-pkce-0000000000000015";
    public const string LaxCode = "code-lax-pkce-0000000000000000016";
    public const string NoneCode = "code-none-pkce-000000000000000014";
    public const string Plugin16Code = "code-plugin-sixteen-0000000000016";
    public const string Verifier = "ABCDEFGHIJKLMNOPQRSTUVWXYZABCDEFGHIJKLMNOPQRSTUVWX";

    private OAuth2EchoUpstream? _upstream;
    private OAuth2Gateway? _gateway;

    internal OAuth2Gateway Gateway => _gateway!;

    public async ValueTask InitializeAsync()
    {
        _upstream = await OAuth2EchoUpstream.StartAsync();
        _gateway = await OAuth2Gateway.StartAsync(Config(Services(_upstream.Port), StandardCredentials(), Tokens(), codes: Codes()));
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

    private static JsonArray Tokens()
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        return
        [
            Token("clientid123", Token1, "1", refreshToken: RefreshToken1),
            Token("clientid123", Token3, "3"),
            Token("clientid1011", Token11, null),
            Token("clientid1011", Token12, null),
            Token("clientid123", GlobalToken, null),
            Token("clientid123", ExpiredToken, "1", expiresIn: 7, createdAt: now - 3600),
            Token("clientid123", Token7, "7"),
            Token("clientid123", Token8, "8"),
            Token("clientid123", "token-scope-eighteen-0000000000018", null, scope: "scope18", refreshToken: RefreshScope18),
            Token("clientid11211", "token-public-client-0000000011211", "1", refreshToken: RefreshPublic),
            Token("clientid333", "token-client-333-00000000000000333", "1", refreshToken: Refresh333),
        ];
    }

    private static JsonArray Codes()
    {
        var challenge = OAuth2PkceText.Challenge(Verifier);
        return
        [
            Code("clientid123", Code1, "1", "1"),
            Code("clientid333", Code333, "1", "1"),
            Code("clientid11211", PkceCode, "1", "1", challenge),
            Code("clientid11211", MismatchCode, "1", "1", "abc12w"),
            Code("clientid123", StrictCode, null, "15", challenge),
            Code("clientid123", LaxCode, null, "16", challenge),
            Code("clientid123", NoneCode, null, "14", challenge),
            Code("clientid123", Plugin16Code, null, "16"),
        ];
    }

    private static JsonArray Services(int port)
    {
        var three = WithThreeScopes();
        return
        [
            Service("1", port, HostRoute("oauth2.test"), OAuth2Plugin("1", three)),
            Service("2", port, HostRoute("example-path.test"), OAuth2Plugin("2")),
            Service("2bis", port, new JsonObject { ["paths"] = new JsonArray("/somepath") }, OAuth2Plugin("2bis")),
            Service("3", port, HostRoute("oauth2_3.test"), OAuth2Plugin("3", new JsonObject { ["hide_credentials"] = true })),
            Service("4", port, HostRoute("oauth2_4.test"), OAuth2Plugin("4", new JsonObject { ["enable_client_credentials"] = true, ["enable_authorization_code"] = false })),
            Service("5", port, HostRoute("oauth2_5.test"), OAuth2Plugin("5", new JsonObject { ["enable_password_grant"] = true, ["enable_authorization_code"] = false, ["realm"] = "test-oauth2" })),
            Service("6", port, HostRoute("oauth2_6.test"), OAuth2Plugin("6", WithThreeScopes(new JsonObject { ["accept_http_if_already_terminated"] = true }))),
            Service("7", port, HostRoute("oauth2_7.test"), OAuth2Plugin("7", WithThreeScopes(new JsonObject { ["anonymous"] = AnonymousId }))),
            Service("8", port, HostRoute("oauth2_8.test"), OAuth2Plugin("8", WithThreeScopes(Global()))),
            Service("9", port, HostRoute("oauth2_9.test"), OAuth2Plugin("9", WithThreeScopes(Global()))),
            Service("10", port, HostRoute("oauth2_10.test"), OAuth2Plugin("10", WithThreeScopes(Global(new JsonObject { ["anonymous"] = MissingAnonymousId })))),
            Service("11", port, HostRoute("oauth2_11.test"), OAuth2Plugin("11", WithThreeScopes(Global(new JsonObject { ["token_expiration"] = 7, ["auth_header_name"] = "custom_header_name" })))),
            Service("12", port, HostRoute("oauth2_12.test"), OAuth2Plugin("12", WithThreeScopes(Global(new JsonObject { ["auth_header_name"] = "custom_header_name", ["hide_credentials"] = true })))),
            Service("13", port, HostRoute("oauth2_13.test"), OAuth2Plugin("13", WithThreeScopes(Global(new JsonObject { ["reuse_refresh_token"] = true })))),
            Service("c", port, HostRoute("oauth2__c.test"), OAuth2Plugin("c", WithThreeScopes(new JsonObject { ["anonymous"] = "no-body" }))),
            Service("14", port, HostRoute("oauth2_14.test"), OAuth2Plugin("14", WithThreeScopes(Global(new JsonObject { ["pkce"] = "none" })))),
            Service("15", port, HostRoute("oauth2_15.test"), OAuth2Plugin("15", WithThreeScopes(Global(new JsonObject { ["pkce"] = "strict" })))),
            Service("16", port, HostRoute("oauth2_16.test"), OAuth2Plugin("16", WithThreeScopes(Global(new JsonObject { ["pkce"] = "lax" })))),
            Service("17", port, HostRoute("oauth2_17.test"), OAuth2Plugin("17", WithThreeScopes(Global()))),
            Service("18", port, HostRoute("oauth2_18.test"), OAuth2Plugin("18", Global(new JsonObject { ["scopes"] = Uris("scope18") }))),
            Service("19", port, HostRoute("oauth2_19.test"), OAuth2Plugin("19", Global(new JsonObject { ["scopes"] = Uris("scope19") }))),
            Service("20", port, HostRoute("oauth2_20.test"), OAuth2Plugin("20", Global(new JsonObject { ["scopes"] = Uris("scope20") }))),
            Service("21", port, HostRoute("oauth2_21.test"), OAuth2Plugin("21", Global(new JsonObject { ["scopes"] = Uris("scope20", "scope21") }))),
        ];
    }

    private static JsonObject Global(JsonObject? extra = null)
    {
        var config = new JsonObject { ["global_credentials"] = true };
        foreach (var (name, value) in extra ?? [])
        {
            config[name] = value?.DeepClone();
        }

        return config;
    }
}
