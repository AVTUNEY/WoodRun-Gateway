using WoodRun.Core.Snapshots;
using WoodRun.Plugins.Traffic.Acme;

namespace WoodRun.Plugins.Traffic.Tests.Acme;

public sealed class AcmeWoodRunStorageTests
{
    private readonly AcmeClock _clock = new();
    private readonly AcmeMemoryEntityStorage _database;
    private readonly AcmeWoodRunStorage _storage;

    public AcmeWoodRunStorageTests()
    {
        _database = new AcmeMemoryEntityStorage(_clock);
        _storage = new AcmeWoodRunStorage(_database, ConfigSnapshot.Empty);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact(DisplayName = "Plugin: acme (storage.woodrun) set returns no error")]
    public async Task Set()
    {
        Assert.Null(await _storage.SetAsync("keyset", "set", null, Token));
        Assert.Null(await _storage.SetAsync("keyset", "set2", null, Token));
    }

    [Fact(DisplayName = "Plugin: acme (storage.woodrun) get returns no error")]
    public async Task Get()
    {
        Assert.Null(await _storage.SetAsync("keyget", "get", null, Token));
        Assert.Equal(AcmeStorageRead.Found("get"), await _storage.GetAsync("keyget", Token));
        Assert.Null(await _storage.SetAsync("keyget", "get2", null, Token));
        Assert.Equal(AcmeStorageRead.Found("get2"), await _storage.GetAsync("keyget", Token));
    }

    [Fact(DisplayName = "Plugin: acme (storage.woodrun) delete returns no error")]
    public async Task Delete()
    {
        Assert.Null(await _storage.SetAsync("keydelete", "delete", null, Token));
        Assert.Equal(AcmeStorageRead.Found("delete"), await _storage.GetAsync("keydelete", Token));
        Assert.Null(await _storage.DeleteAsync("keydelete", Token));
        Assert.Equal(AcmeStorageRead.Missing, await _storage.GetAsync("keydelete", Token));
    }

    [Fact(DisplayName = "Plugin: acme (storage.woodrun) set with ttl returns no error and cleans up expired key")]
    public async Task Set_with_ttl()
    {
        Assert.Null(await _storage.SetAsync("keysetttl", "setttl", 2, Token));
        Assert.Equal(AcmeStorageRead.Found("setttl"), await _storage.GetAsync("keysetttl", Token));

        _clock.Advance(TimeSpan.FromSeconds(2));

        Assert.Equal(AcmeStorageRead.Missing, await _storage.GetAsync("keysetttl", Token));
    }

    [Fact(DisplayName = "Plugin: acme (storage.woodrun) add without ttl returns no error and errors when key exists")]
    public async Task Add_without_ttl()
    {
        Assert.Null(await _storage.AddAsync("keyadd", "add", null, Token));
        Assert.Equal(AcmeStorageRead.Found("add"), await _storage.GetAsync("keyadd", Token));

        Assert.Equal("exists", await _storage.AddAsync("keyadd", "add2", null, Token));
        Assert.Equal(AcmeStorageRead.Found("add"), await _storage.GetAsync("keyadd", Token));
    }

    [Fact(DisplayName = "Plugin: acme (storage.woodrun) add with ttl returns no error and cleans up expired key")]
    public async Task Add_with_ttl()
    {
        Assert.Null(await _storage.AddAsync("keyaddttl", "addttl", 2, Token));
        Assert.Equal(AcmeStorageRead.Found("addttl"), await _storage.GetAsync("keyaddttl", Token));

        _clock.Advance(TimeSpan.FromSeconds(2));

        Assert.Equal(AcmeStorageRead.Missing, await _storage.GetAsync("keyaddttl", Token));
    }

    [Fact(DisplayName = "Plugin: acme (storage.woodrun) list returns all keys, keys with a prefix, and nothing when no match")]
    public async Task List()
    {
        Assert.Null(await _storage.SetAsync("other", " ", null, Token));
        for (var index = 1; index <= 110; index++)
        {
            Assert.Null(await _storage.SetAsync("list_" + index, " ", null, Token));
        }

        var all = await _storage.ListAsync(null, Token);
        Assert.Null(all.Error);
        Assert.Equal(_database.Rows("acme_storage").Select(static row => row["key"]!.GetValue<string>()).Order(StringComparer.Ordinal), all.Keys.Order(StringComparer.Ordinal));

        Assert.Equal(110, (await _storage.ListAsync("list_", Token)).Keys.Count);
        Assert.Empty((await _storage.ListAsync("list__", Token)).Keys);
    }

    [Fact(DisplayName = "Plugin: acme (storage.woodrun) refuses writes when not using a database")]
    public async Task Refuses_writes_without_database()
    {
        var dbless = new AcmeWoodRunStorage(null, ConfigSnapshot.Empty);

        Assert.Equal("[off] cannot create or update 'acme_storage' entities by 'key' when not using a database", await dbless.SetAsync("key", "value", null, Token));
        Assert.Equal("[off] cannot create 'acme_storage' entities when not using a database", await dbless.AddAsync("key", "value", null, Token));
        Assert.Equal(AcmeStorageRead.Missing, await dbless.GetAsync("key", Token));
    }
}
