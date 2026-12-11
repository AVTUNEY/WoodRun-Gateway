using System.Text.Json.Nodes;
using WoodRun.Data.Postgres.Dao;

namespace WoodRun.Data.Postgres.Tests.OAuth2;

public sealed class OAuth2RefreshPostgresTests(OAuth2PostgresAccessFixture fixture) : IClassFixture<OAuth2PostgresAccessFixture>
{
    private const string InvalidToken = """{"error":"invalid_token","error_description":"The access token is invalid or has expired"}""";

    private OAuth2PostgresFlows Flows => fixture.Flows;

    [Fact(DisplayName = "Refresh Token refreshes an valid access token")]
    public async Task Refreshes() =>
        await OAuth2PostgresAssert.TokenAsync(await PostAsync(Refresh((await Flows.ProvisionTokenAsync())["refresh_token"]!.GetValue<string>())));

    [Fact(DisplayName = "Refresh Token refreshes public app without a secret")]
    public async Task Refreshes_a_public_app()
    {
        var (challenge, verifier) = OAuth2PostgresFlows.PkceTokens();
        var token = await Flows.ProvisionTokenAsync(clientId: "clientid11211", secret: null, challenge: challenge, verifier: verifier);
        var body = new JsonObject { ["refresh_token"] = token["refresh_token"]!.GetValue<string>(), ["client_id"] = "clientid11211", ["grant_type"] = "refresh_token" };

        await OAuth2PostgresAssert.TokenAsync(await PostAsync(body));
    }

    [Fact(DisplayName = "Refresh Token expires after 5 seconds")]
    public async Task Expires_and_refreshes()
    {
        var token = await Flows.ProvisionTokenAsync();
        var accessToken = token["access_token"]!.GetValue<string>();
        using (var first = await Flows.GetAsync("/request", "oauth2.test", ("authorization", "bearer " + accessToken)))
        {
            Assert.Equal(200, (int)first.StatusCode);
        }

        var id = (await OAuth2PostgresAssert.SelectAsync(fixture.Gateway, "oauth2_tokens", "access_token", accessToken))!["id"]!.GetValue<string>();
        await WaitForStatusAsync("oauth2.test", accessToken, 401, InvalidToken);
        var refreshed = await OAuth2PostgresAssert.TokenAsync(await PostAsync(Refresh(token["refresh_token"]!.GetValue<string>())));

        Assert.NotEqual(accessToken, refreshed["access_token"]!.GetValue<string>());
        Assert.NotEqual(token["refresh_token"]!.GetValue<string>(), refreshed["refresh_token"]!.GetValue<string>());
        Assert.Null((await fixture.Gateway.Host.Node.Database!.Daos["oauth2_tokens"].SelectAsync(new JsonObject { ["id"] = id }, DaoOptions.Default, TestContext.Current.CancellationToken)).Value);
    }

    [Fact(DisplayName = "Refresh Token does rewrite non-persistent refresh tokens")]
    public async Task Rewrites_non_persistent_refresh_tokens()
    {
        var token = await Flows.ProvisionTokenAsync();
        var refreshed = await Flows.RefreshAsync(token["refresh_token"]!.GetValue<string>());

        Assert.NotEqual(token["refresh_token"]!.GetValue<string>(), refreshed["refresh_token"]!.GetValue<string>());
    }

    [Fact(DisplayName = "Refresh Token does not rewrite persistent refresh tokens")]
    public async Task Keeps_persistent_refresh_tokens()
    {
        var token = await Flows.ProvisionTokenAsync("oauth2_13.test");
        var refreshed = await Flows.RefreshAsync(token["refresh_token"]!.GetValue<string>(), "oauth2_13.test");
        var byAccess = (await OAuth2PostgresAssert.SelectAsync(fixture.Gateway, "oauth2_tokens", "access_token", refreshed["access_token"]!.GetValue<string>()))!;
        var byRefresh = (await OAuth2PostgresAssert.SelectAsync(fixture.Gateway, "oauth2_tokens", "refresh_token", token["refresh_token"]!.GetValue<string>()))!;
        Assert.Equal(byAccess["id"]!.GetValue<string>(), byRefresh["id"]!.GetValue<string>());

        var dao = fixture.Gateway.Host.Node.Database!.Daos["oauth2_tokens"];
        await dao.UpdateAsync(new JsonObject { ["id"] = byRefresh["id"]!.GetValue<string>() }, new JsonObject { ["created_at"] = 123 }, DaoOptions.Default, TestContext.Current.CancellationToken);
        await WaitForStatusAsync("oauth2_13.test", refreshed["access_token"]!.GetValue<string>(), 401, InvalidToken);
        var final = await Flows.RefreshAsync(refreshed["refresh_token"]!.GetValue<string>(), "oauth2_13.test");
        using var last = await fixture.Gateway.Proxy.SendAsync(new HttpRequestMessage(HttpMethod.Get, "/request") { Headers = { Host = "oauth2_13.test", Authorization = new("bearer", final["access_token"]!.GetValue<string>()) } }, TestContext.Current.CancellationToken);

        Assert.Equal("bearer " + final["access_token"], (await OAuth2PostgresFlows.JsonAsync(last, 200))["headers"]!["authorization"]!.GetValue<string>());
    }

    [Fact(DisplayName = "Making a request refreshing token fails when scope is mismatching")]
    public async Task Scope_mismatch()
    {
        var token = await ScopedTokenAsync("scope18", "oauth2_18.test");

        Assert.Equal("""{"error":"invalid_scope","error_description":"Scope mismatch"}""", (await OAuth2PostgresFlows.JsonAsync(await PostAsync(Refresh(token), "oauth2_19.test"), 400)).ToJsonString());
    }

    [Fact(DisplayName = "Making a request refreshing token succeeds when scope is a subset")]
    public async Task Scope_subset() =>
        await OAuth2PostgresFlows.JsonAsync(await PostAsync(Refresh(await ScopedTokenAsync("scope20", "oauth2_20.test")), "oauth2_21.test"), 200);

    private async Task<string> ScopedTokenAsync(string scope, string host)
    {
        var authorize = new JsonObject { ["provision_key"] = "provision123", ["client_id"] = "clientid123", ["response_type"] = "code", ["scope"] = scope, ["state"] = "hello", ["authenticated_userid"] = "userid123" };
        var redirect = (await OAuth2PostgresFlows.JsonAsync(await Flows.PostAsync("/oauth2/authorize", host, authorize), 200))["redirect_uri"]!.GetValue<string>();
        var code = redirect.Split("code=")[1].Split('&')[0];
        var exchange = new JsonObject { ["code"] = code, ["client_id"] = "clientid123", ["client_secret"] = "secret123", ["grant_type"] = "authorization_code", ["redirect_uri"] = "http://google.test/callback" };
        return (await OAuth2PostgresFlows.JsonAsync(await Flows.PostAsync("/oauth2/token", host, exchange), 200))["refresh_token"]!.GetValue<string>();
    }

    private async Task WaitForStatusAsync(string host, string accessToken, int status, string body)
    {
        for (var attempt = 0; attempt < 80; attempt++)
        {
            using var response = await Flows.GetAsync("/request", host, ("Authorization", "bearer " + accessToken));
            if ((int)response.StatusCode == status)
            {
                Assert.Equal(body, (await OAuth2PostgresFlows.JsonAsync(response, status)).ToJsonString());
                Assert.Equal("Bearer error=\"invalid_token\", error_description=\"The access token is invalid or has expired\"", string.Join(", ", response.Headers.GetValues("WWW-Authenticate")));
                return;
            }

            await Task.Delay(100, TestContext.Current.CancellationToken);
        }

        Assert.Fail("the token never answered " + status);
    }

    private static JsonObject Refresh(string refreshToken) =>
        new() { ["refresh_token"] = refreshToken, ["client_id"] = "clientid123", ["client_secret"] = "secret123", ["grant_type"] = "refresh_token" };

    private Task<HttpResponseMessage> PostAsync(JsonObject body, string host = "oauth2.test") =>
        Flows.PostAsync("/oauth2/token", host, body);
}
