namespace WoodRun.Clustering.Tests;

public sealed class ConfigCacheTests : IDisposable
{
    private readonly string _prefix = Directory.CreateTempSubdirectory("woodrun-cache-").FullName;

    [Fact]
    public void Load_NoFile_ReturnsNull() => Assert.Null(ConfigCache.Load(_prefix));

    [Fact]
    public async Task Load_SavedUpdate_ReturnsTheSameConfigAndHashes()
    {
        var update = new ConfigUpdate(new JsonObject { ["services"] = new JsonArray() }, "hash", new Dictionary<string, string> { ["config"] = "hash" });

        await ConfigCache.SaveAsync(_prefix, update, TestContext.Current.CancellationToken);
        var loaded = ConfigCache.Load(_prefix);

        Assert.NotNull(loaded);
        Assert.True(JsonNode.DeepEquals(update.Config, loaded.Config));
        Assert.Equal("hash", loaded.Hash);
        Assert.Equal(update.Hashes, loaded.Hashes);
    }

    [Fact]
    public async Task Load_CorruptFile_ReturnsNull()
    {
        await File.WriteAllTextAsync(Path.Combine(_prefix, ConfigCache.FileName), "broken", TestContext.Current.CancellationToken);

        Assert.Null(ConfigCache.Load(_prefix));
    }

    public void Dispose() => Directory.Delete(_prefix, recursive: true);
}
