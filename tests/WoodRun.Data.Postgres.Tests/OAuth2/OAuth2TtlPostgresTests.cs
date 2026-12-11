using System.Text.Json.Nodes;

namespace WoodRun.Data.Postgres.Tests.OAuth2;

public sealed class OAuth2TtlPostgresTests(PostgresServer server)
{
    [Fact(DisplayName = "Plugin: oauth2 (ttl) refresh token is deleted after defined TTL")]
    public async Task Deleted_after_the_ttl()
    {
        await using var gateway = await StartAsync();
        var token = await new OAuth2PostgresFlows(gateway).ProvisionTokenAsync("oauth2_21.refresh.test", "clientid7890", "secret7890");
        var accessToken = token["access_token"]!.GetValue<string>();

        Assert.NotNull(await OAuth2PostgresAssert.SelectAsync(gateway, "oauth2_tokens", "access_token", accessToken));
        for (var attempt = 0; attempt < 30 && await OAuth2PostgresAssert.SelectAsync(gateway, "oauth2_tokens", "access_token", accessToken) is not null; attempt++)
        {
            await Task.Delay(100, TestContext.Current.CancellationToken);
        }

        Assert.Null(await OAuth2PostgresAssert.SelectAsync(gateway, "oauth2_tokens", "access_token", accessToken));
    }

    [Fact(DisplayName = "Plugin: oauth2 (ttl) refresh token is not deleted when when TTL is 0 == never")]
    public async Task Kept_without_a_ttl()
    {
        await using var gateway = await StartAsync();
        var token = await new OAuth2PostgresFlows(gateway).ProvisionTokenAsync("oauth2_22.refresh.test", "clientid7890", "secret7890");
        var accessToken = token["access_token"]!.GetValue<string>();

        Assert.NotNull(await OAuth2PostgresAssert.SelectAsync(gateway, "oauth2_tokens", "access_token", accessToken));
        await Task.Delay(2200, TestContext.Current.CancellationToken);
        Assert.NotNull(await OAuth2PostgresAssert.SelectAsync(gateway, "oauth2_tokens", "access_token", accessToken));
    }

    private async Task<OAuth2PostgresGateway> StartAsync()
    {
        var gateway = await OAuth2PostgresGateway.StartAsync(server);
        await RouteAsync(gateway, "oauth2_21.refresh.test", 2);
        await RouteAsync(gateway, "oauth2_22.refresh.test", 0);
        await gateway.CreateAsync("/consumers", new() { ["username"] = "bobo" });
        await gateway.CreateAsync("/consumers/bobo/oauth2", new() { ["client_id"] = "clientid7890", ["client_secret"] = "secret7890", ["redirect_uris"] = new JsonArray("http://google.test/callback"), ["name"] = "testapp" });
        await gateway.WaitForRouteAsync("oauth2_22.refresh.test");
        return gateway;
    }

    private static async Task RouteAsync(OAuth2PostgresGateway gateway, string host, int ttl)
    {
        var service = await gateway.CreateAsync("/services", new() { ["host"] = "127.0.0.1" });
        var route = await gateway.CreateAsync($"/services/{service["id"]}/routes", new() { ["hosts"] = new JsonArray(host), ["protocols"] = new JsonArray("http", "https") });
        var config = new JsonObject { ["enable_authorization_code"] = true, ["mandatory_scope"] = false, ["provision_key"] = "provision123", ["global_credentials"] = false, ["refresh_token_ttl"] = ttl };
        await gateway.CreateAsync($"/routes/{route["id"]}/plugins", new() { ["name"] = "oauth2", ["config"] = config });
    }
}
