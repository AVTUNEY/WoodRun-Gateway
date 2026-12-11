using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace WoodRun.Data.Postgres.Tests.Acme;

public sealed class AcmeAccessPostgresTests(PostgresServer server)
{
    private const string DummyId = "ZR02iVO6PFywzFLj6igWHd6fnK2R07C-97dkQKC7vJo";
    private const string DoDomain = "acme.noatld";
    private const string SkipDomain = "notacme.noatld";
    private const string ChallengePath = "/.well-known/acme-challenge/" + DummyId;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact(DisplayName = "Plugin: acme (handler.access) [#postgres] terminates validation path, honours the whitelist and escapes wildcard dots")]
    public async Task Serves_challenges_for_whitelisted_domains()
    {
        await using var gateway = await StartAsync(new JsonObject { ["domains"] = new JsonArray(DoDomain, "*.subdomain." + DoDomain) });

        using var missing = await gateway.GetAsync("/.well-known/acme-challenge/yay", DoDomain);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Contains("Not found", await missing.Content.ReadAsStringAsync(Token), StringComparison.Ordinal);
        using var found = await gateway.GetAsync(ChallengePath, DoDomain);
        Assert.Equal("isme\n", await found.Content.ReadAsStringAsync(Token));
        using var outside = await gateway.GetAsync("/.well-known/acme-challenge/yay", SkipDomain);
        Assert.Equal(HttpStatusCode.Unauthorized, outside.StatusCode);
        using var wildcard = await gateway.GetAsync(ChallengePath, "a.subdomain." + DoDomain);
        Assert.Equal("isme", (await wildcard.Content.ReadAsStringAsync(Token)).Trim());
        using var unescaped = await gateway.GetAsync(ChallengePath, "asdsubdomain." + DoDomain);
        Assert.Equal(HttpStatusCode.Unauthorized, unescaped.StatusCode);
    }

    [Fact(DisplayName = "Plugin: acme (handler.access) allow any domain (via admin API) [#postgres] allow any domain")]
    public async Task Allows_any_domain_added_through_the_admin_api()
    {
        await using var gateway = await StartAsync(null);
        using var created = await gateway.Admin.PostAsJsonAsync("/plugins", new JsonObject { ["name"] = "acme", ["config"] = Config(new JsonObject { ["allow_any_domain"] = true }) }, Token);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        await AcmePostgresGateway.WaitUntilAsync(async () =>
        {
            using var response = await gateway.GetAsync(ChallengePath, "a.subdomain." + DoDomain);
            return response.StatusCode == HttpStatusCode.OK;
        });
        using var other = await gateway.GetAsync(ChallengePath, "asdsubdomain." + DoDomain);
        Assert.Equal("isme", (await other.Content.ReadAsStringAsync(Token)).Trim());
        using var defaultHost = await gateway.Proxy.GetAsync(ChallengePath, Token);
        Assert.Equal("isme", (await defaultHost.Content.ReadAsStringAsync(Token)).Trim());
    }

    [Fact(DisplayName = "Plugin: acme (handler.access) deny IPv4 [#postgres] doesn't terminate validation path with host is an ipv4")]
    public async Task Denies_ipv4_hosts()
    {
        await using var gateway = await StartAsync(new JsonObject
        {
            ["allow_any_domain"] = true,
            ["enable_ipv4_common_name"] = false,
            ["domains"] = new JsonArray(DoDomain, "*.subdomain." + DoDomain),
        });

        using var found = await gateway.GetAsync(ChallengePath, DoDomain);
        Assert.Equal("isme\n", await found.Content.ReadAsStringAsync(Token));
        using var ipv4 = await gateway.GetAsync("/.well-known/acme-challenge/yay", "10.42.0.42");
        Assert.Equal(HttpStatusCode.Unauthorized, ipv4.StatusCode);
    }

    private async Task<AcmePostgresGateway> StartAsync(JsonObject? acme)
    {
        var gateway = await AcmePostgresGateway.StartAsync(server);
        await Created(gateway.PostAsync("/routes", new JsonObject { ["paths"] = new JsonArray("/") }));
        if (acme is not null)
        {
            await Created(gateway.PostAsync("/plugins", new JsonObject { ["name"] = "acme", ["config"] = Config(acme) }));
        }

        await Created(gateway.PostAsync("/plugins", new JsonObject { ["name"] = "key-auth" }));
        var seeded = await gateway.Storage.InsertAsync("acme_storage", new JsonObject { ["key"] = DummyId + "#http-01", ["value"] = "isme" }, null, Token);
        Assert.Null(seeded.Error);
        await AcmePostgresGateway.WaitUntilAsync(async () =>
        {
            using var response = await gateway.GetAsync("/", SkipDomain);
            return response.StatusCode == HttpStatusCode.Unauthorized;
        });
        return gateway;
    }

    private static JsonObject Config(JsonObject extra)
    {
        var config = new JsonObject { ["account_email"] = "test@test.com", ["api_uri"] = "https://api.acme.org", ["storage"] = "woodrun" };
        foreach (var (name, value) in extra)
        {
            config[name] = value?.DeepClone();
        }

        return config;
    }

    private static async Task Created(Task<HttpResponseMessage> sending)
    {
        using var response = await sending;
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
}
