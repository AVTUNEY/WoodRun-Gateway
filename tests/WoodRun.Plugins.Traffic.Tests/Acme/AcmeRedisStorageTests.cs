using System.Globalization;
using Microsoft.Extensions.Logging.Abstractions;
using WoodRun.Plugins.Traffic.Acme;

namespace WoodRun.Plugins.Traffic.Tests.Acme;

public sealed class AcmeRedisStorageTests : IAsyncLifetime
{
    private AcmeFakeRedis _redis = null!;
    private AcmeFakeRedis _redisSsl = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public ValueTask InitializeAsync()
    {
        _redis = AcmeFakeRedis.Start();
        _redisSsl = AcmeFakeRedis.Start(tls: true);
        return ValueTask.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        await _redis.DisposeAsync();
        await _redisSsl.DisposeAsync();
    }

    [Fact(DisplayName = "Plugin: acme (storage.redis) should successfully connect to the Redis SSL port")]
    public async Task Connects_to_the_ssl_port()
    {
        var storage = Storage(new AcmeRedisOptions { Port = _redisSsl.Port, Database = 0, Ssl = true, SslVerify = false });

        Assert.Null(await storage.SetAsync("foo", "bar", 10, Token));
        Assert.Equal(AcmeStorageRead.Found("bar"), await storage.GetAsync("foo", Token));
    }

    [Fact(DisplayName = "Plugin: acme (storage.redis) when using config adapter should successfully connect to the Redis SSL port")]
    public async Task Connects_through_the_config_adapter()
    {
        var config = new AcmeRedisStorageConfig
        {
            Host = "127.0.0.1",
            Port = _redis.Port,
            Database = 0,
            ExtraOptions = new AcmeRedisExtraOptions { Namespace = "test", ScanCount = 13 },
        };
        var storage = Storage(AcmeRedisOptions.Adapt(config));

        Assert.Null(await storage.SetAsync("foo", "bar", 10, Token));
        Assert.Equal(AcmeStorageRead.Found("bar"), await storage.GetAsync("foo", Token));
    }

    [Fact(DisplayName = "Plugin: acme (storage.redis) redis namespace set")]
    public async Task Namespace_set()
    {
        var storage = Namespaced("test");

        Assert.Null(await storage.SetAsync("key1", "1", 10, Token));
        Assert.Null(await storage.SetAsync("key1", "new value", 10, Token));
    }

    [Fact(DisplayName = "Plugin: acme (storage.redis) redis namespace get")]
    public async Task Namespace_get()
    {
        var storage = Namespaced("test");

        Assert.Null(await storage.SetAsync("key2", "2", 10, Token));
        Assert.Equal(AcmeStorageRead.Found("2"), await storage.GetAsync("key2", Token));
    }

    [Fact(DisplayName = "Plugin: acme (storage.redis) redis namespace delete")]
    public async Task Namespace_delete()
    {
        var storage = Namespaced("test");
        Assert.Null(await storage.SetAsync("key3", "3", 10, Token));
        Assert.Equal(AcmeStorageRead.Found("3"), await storage.GetAsync("key3", Token));

        Assert.Null(await storage.DeleteAsync("key3", Token));
        Assert.Equal(AcmeStorageRead.Missing, await storage.GetAsync("key3", Token));
        Assert.Null(await storage.DeleteAsync("key3", Token));
    }

    [Fact(DisplayName = "Plugin: acme (storage.redis) redis namespace add")]
    public async Task Namespace_add()
    {
        var storage = Namespaced("test");
        Assert.Null(await storage.SetAsync("key4", "4", 10, Token));
        Assert.Equal("exists", await storage.AddAsync("key4", "5", 10, Token));
        Assert.Equal(AcmeStorageRead.Found("4"), await storage.GetAsync("key4", Token));

        Assert.Null(await storage.AddAsync("key5", "5", 10, Token));
        Assert.Equal(AcmeStorageRead.Found("5"), await storage.GetAsync("key5", Token));
    }

    [Fact(DisplayName = "Plugin: acme (storage.redis) redis namespace list")]
    public async Task Namespace_list()
    {
        var storage = Namespaced("test");
        Assert.Null(await storage.SetAsync("prefix1", "bb--", 10, Token));
        Assert.Null(await storage.SetAsync("pref-x2", "aa--", 10, Token));
        Assert.Null(await storage.SetAsync("prefix3", "aa--", 10, Token));

        var listed = await storage.ListAsync("prefix", Token);
        Assert.Null(listed.Error);
        Assert.Equal(["prefix1", "prefix3"], listed.Keys.Order(StringComparer.Ordinal));

        var none = await storage.ListAsync("nonexistent", Token);
        Assert.Null(none.Error);
        Assert.Empty(none.Keys);
    }

    [Fact(DisplayName = "Plugin: acme (storage.redis) redis namespace list with scan count")]
    public async Task Namespace_list_with_scan_count()
    {
        var storage = Storage(new AcmeRedisOptions { Port = _redis.Port, Database = 0, Namespace = "namespace1", ScanCount = 20 });
        for (var index = 1; index <= 50; index++)
        {
            Assert.Null(await storage.SetAsync(Key(index), index.ToString(CultureInfo.InvariantCulture), 10, Token));
        }

        var listed = await storage.ListAsync("scan-count", Token);

        Assert.Null(listed.Error);
        Assert.Equal(Enumerable.Range(1, 50).Select(Key), listed.Keys.Order(StringComparer.Ordinal));
    }

    [Fact(DisplayName = "Plugin: acme (storage.redis) redis namespace isolation")]
    public async Task Namespace_isolation()
    {
        var storages = new[] { Namespaced(""), Namespaced("namespace1"), Namespaced("namespace2") };
        for (var writer = 0; writer < storages.Length; writer++)
        {
            Assert.Null(await storages[writer].SetAsync("isolation", writer.ToString(CultureInfo.InvariantCulture), 10, Token));
            for (var reader = 0; reader < storages.Length; reader++)
            {
                var expected = reader <= writer ? AcmeStorageRead.Found(reader.ToString(CultureInfo.InvariantCulture)) : AcmeStorageRead.Missing;
                Assert.Equal(expected, await storages[reader].GetAsync("isolation", Token));
            }
        }
    }

    private static string Key(int index) => string.Create(CultureInfo.InvariantCulture, $"scan-count:{index:00}");

    private AcmeRedisStorage Namespaced(string name) => Storage(new AcmeRedisOptions { Port = _redis.Port, Database = 0, Namespace = name });

    private static AcmeRedisStorage Storage(AcmeRedisOptions options) => new(options, NullLogger.Instance);
}
