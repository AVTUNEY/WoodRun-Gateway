using System.Text.Json.Nodes;
using static WoodRun.Plugins.Auth.Tests.OAuth2.OAuth2AccessFixture;

namespace WoodRun.Plugins.Auth.Tests.OAuth2;

public sealed class OAuth2AccessTokenTests(OAuth2AccessFixture fixture) : IClassFixture<OAuth2AccessFixture>
{
    private const string TokenPath = "/oauth2/token";
    private const string InvalidClient = """{"error":"invalid_client","error_description":"Invalid client authentication"}""";
    private const string InvalidCode = """{"error":"invalid_request","error_description":"Invalid code"}""";
    private const string VerifierRequired = """{"error":"invalid_request","error_description":"code_verifier is required for PKCE authorization requests"}""";
    private const string VerifierLength = """{"error":"invalid_request","error_description":"code_verifier must be between 43 and 128 characters"}""";
    private const string InvalidGrant = """{"error":"invalid_grant","error_description":"Invalid code"}""";

    [Fact(DisplayName = "returns an error when nothing is being sent")]
    public async Task Nothing_sent()
    {
        using var response = await OAuth2Gateway.SendAsync(fixture.Gateway.ProxySsl, HttpMethod.Post, TokenPath, "oauth2.test");

        await OAuth2Assert.JsonAsync(response, 400, InvalidClient);
        OAuth2Assert.NoStore(response);
    }

    [Fact(DisplayName = "returns an error when only the code is being sent")]
    public async Task Only_code()
    {
        using var response = await PostAsync(new() { ["code"] = Code1 });

        await OAuth2Assert.JsonAsync(response, 400, InvalidClient);
        OAuth2Assert.NoStore(response);
    }

    [Fact(DisplayName = "returns an error when only the code and client_secret are being sent")]
    public async Task Only_code_and_secret()
    {
        using var response = await PostAsync(new() { ["code"] = Code1, ["client_secret"] = "secret123" });

        await OAuth2Assert.JsonAsync(response, 400, InvalidClient);
        OAuth2Assert.NoStore(response);
    }

    [Fact(DisplayName = "returns an error when grant_type is not being sent")]
    public async Task Missing_grant_type() =>
        await OAuth2Assert.JsonAsync(await PostAsync(new() { ["code"] = Code1, ["client_id"] = "clientid123", ["client_secret"] = "secret123" }), 400, OAuth2Assert.Error("unsupported_grant_type", "Invalid grant_type"));

    [Fact(DisplayName = "returns an error with a wrong code")]
    public async Task Wrong_code() =>
        await OAuth2Assert.JsonAsync(await PostAsync(Exchange(Code1 + "hello")), 400, InvalidCode);

    [Fact(DisplayName = "fails when the client used for the code is not the same client used for the token")]
    public async Task Code_of_another_client()
    {
        var body = Exchange(Code333);
        body["state"] = "wot";

        await OAuth2Assert.JsonAsync(await PostAsync(body), 400, OAuth2Assert.Error("invalid_request", "Invalid code", "wot"));
    }

    [Fact(DisplayName = "fails when an authorization code is used by another application")]
    public async Task Code_used_by_another_application() =>
        await OAuth2Assert.JsonAsync(await PostAsync(Exchange(Code1, "clientid789", "secret789")), 400, InvalidCode);

    [Fact(DisplayName = "fails when an authorization code is used for another API")]
    public async Task Code_used_for_another_api() =>
        await OAuth2Assert.JsonAsync(await PostAsync(Exchange(Code1), "oauth2_3.test"), 400, InvalidCode);

    [Fact(DisplayName = "fails when a secret provided for public app")]
    public async Task Secret_for_public_app()
    {
        var body = PublicExchange(PkceCode, Verifier);
        body["client_secret"] = "secret11211";

        await OAuth2Assert.JsonAsync(await PostAsync(body), 400, OAuth2Assert.Error("invalid_request", "client_secret is disallowed for public clients"));
    }

    [Fact(DisplayName = "fails when a secret provided for public app in header")]
    public async Task Secret_for_public_app_in_header()
    {
        var body = new JsonObject { ["code"] = PkceCode, ["grant_type"] = "authorization_code", ["code_verifier"] = Verifier };

        using var response = await PostAsync(body, headers: [("Authorization", "Basic Y2xpZW50aWQxMTIxMTpzZWNyZXQxMTIxMQ==")]);

        await OAuth2Assert.JsonAsync(response, 400, OAuth2Assert.Error("invalid_request", "client_secret is disallowed for public clients"));
    }

    [Fact(DisplayName = "fails when no code_verifier provided for public app")]
    public async Task Missing_verifier_for_public_app() =>
        await OAuth2Assert.JsonAsync(await PostAsync(PublicExchange(PkceCode, null)), 400, VerifierRequired);

    [Fact(DisplayName = "fails when code verifier is greater than 128 characters")]
    public async Task Verifier_too_long() =>
        await OAuth2Assert.JsonAsync(await PostAsync(PublicExchange(PkceCode, string.Concat(Enumerable.Repeat("abc123", 30)))), 400, VerifierLength);

    [Fact(DisplayName = "fails when code verifier is less than 43 characters")]
    public async Task Verifier_too_short() =>
        await OAuth2Assert.JsonAsync(await PostAsync(PublicExchange(PkceCode, "abc123")), 400, VerifierLength);

    [Fact(DisplayName = "fails when code verifier is missing")]
    public async Task Verifier_missing() =>
        await OAuth2Assert.JsonAsync(await PostAsync(PublicExchange(PkceCode, null)), 400, VerifierRequired);

    [Fact(DisplayName = "fails when code verifier is empty")]
    public async Task Verifier_empty() =>
        await OAuth2Assert.JsonAsync(await PostAsync(PublicExchange(MismatchCode, "")), 400, VerifierLength);

    [Fact(DisplayName = "fails when code verifier is not a string")]
    public async Task Verifier_not_a_string()
    {
        var body = PublicExchange(MismatchCode, null);
        body["code_verifier"] = 12;

        await OAuth2Assert.JsonAsync(await PostAsync(body), 400, OAuth2Assert.Error("invalid_request", "code_verifier is not a string"));
    }

    [Fact(DisplayName = "fails when code verifier does not match challenge")]
    public async Task Verifier_mismatch() =>
        await OAuth2Assert.JsonAsync(await PostAsync(PublicExchange(MismatchCode, "abcdelfhigklmnopqrstuvwxyz0123456789abcdefg")), 400, InvalidGrant);

    [Fact(DisplayName = "fails when code verifier does not match challenge for confidential app when conf.pkce is strict")]
    public async Task Verifier_mismatch_for_strict_confidential_app()
    {
        var body = Exchange(StrictCode);
        body["code_verifier"] = "abcdelfhigklmnopqrstuvwxyz0123456789abcdefg";

        await OAuth2Assert.JsonAsync(await PostAsync(body, "oauth2_15.test"), 400, InvalidGrant);
    }

    [Fact(DisplayName = "fails when wrong auth code provided for public app")]
    public async Task Wrong_code_for_public_app() =>
        await OAuth2Assert.JsonAsync(await PostAsync(PublicExchange("wrong" + PkceCode, Verifier)), 400, InvalidCode);

    [Fact(DisplayName = "fails when no auth code provided for public app")]
    public async Task No_code_for_public_app()
    {
        var body = new JsonObject { ["client_id"] = "clientid11211", ["grant_type"] = "authorization_code", ["code_verifier"] = "verifier" };

        await OAuth2Assert.JsonAsync(await PostAsync(body), 400, InvalidCode);
    }

    [Fact(DisplayName = "fails when no secret provided for confidential app")]
    public async Task No_secret_for_confidential_app()
    {
        var body = new JsonObject { ["code"] = Code1, ["client_id"] = "clientid123", ["grant_type"] = "authorization_code" };

        await OAuth2Assert.JsonAsync(await PostAsync(body), 400, InvalidClient);
    }

    [Theory(DisplayName = "fails when no code verifier provided for confidential app with pkce")]
    [InlineData(StrictCode, "oauth2_15.test")]
    [InlineData(LaxCode, "oauth2_16.test")]
    [InlineData(NoneCode, "oauth2_14.test")]
    public async Task Missing_verifier_for_confidential_app(string code, string host) =>
        await OAuth2Assert.JsonAsync(await PostAsync(Exchange(code), host), 400, VerifierRequired);

    [Fact(DisplayName = "fails when exchanging a code created by a different plugin instance when both plugin instances set global_credentials to true")]
    public async Task Code_from_another_plugin_instance() =>
        await OAuth2Assert.JsonAsync(await PostAsync(Exchange(Plugin16Code), "oauth2_17.test"), 400, InvalidCode);

    [Fact(DisplayName = "succeeds when using code challenge: answers 500 in DB-less mode because tokens cannot be stored")]
    public async Task Exchange_needs_a_database()
    {
        using var response = await PostAsync(PublicExchange(PkceCode, Verifier));

        Assert.Equal(500, (int)response.StatusCode);
    }

    private static JsonObject Exchange(string code, string clientId = "clientid123", string secret = "secret123") => new()
    {
        ["code"] = code,
        ["client_id"] = clientId,
        ["client_secret"] = secret,
        ["grant_type"] = "authorization_code",
    };

    private static JsonObject PublicExchange(string code, string? verifier)
    {
        var body = new JsonObject { ["code"] = code, ["client_id"] = "clientid11211", ["grant_type"] = "authorization_code" };
        if (verifier is not null)
        {
            body["code_verifier"] = verifier;
        }

        return body;
    }

    private Task<HttpResponseMessage> PostAsync(JsonObject body, string host = "oauth2.test", IEnumerable<(string, string)>? headers = null) =>
        OAuth2Gateway.SendAsync(fixture.Gateway.ProxySsl, HttpMethod.Post, TokenPath, host, body, headers);
}
