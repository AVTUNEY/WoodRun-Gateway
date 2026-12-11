using System.Globalization;
using WoodRun.Plugins.Traffic.Acme;

namespace WoodRun.Data.Postgres.Tests.Acme;

public sealed class AcmeWoodRunStoragePostgresTests(PostgresServer server)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact(DisplayName = "Plugin: acme (storage.woodrun) [#postgres] new, set, get and delete return no error")]
    public async Task Sets_gets_and_deletes()
    {
        await using var gateway = await AcmePostgresGateway.StartAsync(server);
        var storage = Storage(gateway);

        Assert.Null(await storage.SetAsync("set", "set", null, Token));
        Assert.Null(await storage.SetAsync("set", "set2", null, Token));
        Assert.Null(await storage.SetAsync("get", "get", null, Token));
        Assert.Equal(AcmeStorageRead.Found("get"), await storage.GetAsync("get", Token));
        Assert.Null(await storage.SetAsync("get", "get2", null, Token));
        Assert.Equal(AcmeStorageRead.Found("get2"), await storage.GetAsync("get", Token));
        Assert.Null(await storage.SetAsync("delete", "delete", null, Token));
        Assert.Equal(AcmeStorageRead.Found("delete"), await storage.GetAsync("delete", Token));
        Assert.Null(await storage.DeleteAsync("delete", Token));
        Assert.Equal(AcmeStorageRead.Missing, await storage.GetAsync("delete", Token));
    }

    [Fact(DisplayName = "Plugin: acme (storage.woodrun) [#postgres] set with ttl, add with and without ttl")]
    public async Task Expires_and_adds()
    {
        await using var gateway = await AcmePostgresGateway.StartAsync(server);
        var storage = Storage(gateway);

        Assert.Null(await storage.SetAsync("setttl", "setttl", 2, Token));
        Assert.Equal(AcmeStorageRead.Found("setttl"), await storage.GetAsync("setttl", Token));
        Assert.Null(await storage.AddAsync("add", "add", null, Token));
        Assert.Equal("exists", await storage.AddAsync("add", "add2", null, Token));
        Assert.Equal(AcmeStorageRead.Found("add"), await storage.GetAsync("add", Token));
        Assert.Null(await storage.AddAsync("addttl", "addttl", 2, Token));
        Assert.Equal(AcmeStorageRead.Found("addttl"), await storage.GetAsync("addttl", Token));

        await Task.Delay(TimeSpan.FromSeconds(2.5), Token);

        Assert.Equal(AcmeStorageRead.Missing, await storage.GetAsync("setttl", Token));
        Assert.Equal(AcmeStorageRead.Missing, await storage.GetAsync("addttl", Token));
    }

    [Fact(DisplayName = "Plugin: acme (storage.woodrun) [#postgres] list returns all keys, prefixed keys and nothing when no match")]
    public async Task Lists_keys()
    {
        await using var gateway = await AcmePostgresGateway.StartAsync(server);
        var storage = Storage(gateway);
        for (var index = 1; index <= 10; index++)
        {
            Assert.Null(await storage.SetAsync("list_" + index.ToString(CultureInfo.InvariantCulture), " ", null, Token));
        }

        var all = await storage.ListAsync(null, Token);
        var page = await gateway.Storage.PageAsync("acme_storage", 100, null, Token);
        Assert.Null(all.Error);
        Assert.Equal(page.Entities.Select(static row => row["key"]!.GetValue<string>()).Order(StringComparer.Ordinal), all.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(10, (await storage.ListAsync("list_", Token)).Keys.Count);
        Assert.Empty((await storage.ListAsync("list__", Token)).Keys);
    }

    private static AcmeWoodRunStorage Storage(AcmePostgresGateway gateway) =>
        new(gateway.Storage, gateway.Host.Node.Snapshots.Current);
}
