using System.Text.Json.Nodes;
using WoodRun.Plugins.Traffic.Acme;

namespace WoodRun.Plugins.Traffic.Tests.Acme;

public sealed class AcmeClientNewTests
{
    [Theory(DisplayName = "Plugin: acme (client.new) rejects invalid account config")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Rejects_invalid_account_config(bool dbless)
    {
        var config = new AcmeConfig
        {
            Storage = "shm",
            StorageConfig = new AcmeStorageConfig { Shm = null },
            ApiUri = AcmeClientConfigs.Proper.ApiUri,
            AccountEmail = "notme@exmaple.com",
        };

        var (client, error) = await AcmeAccounts.NewClientAsync(AcmeClientConfigs.Runtime(dbless).Context(), config, TestContext.Current.CancellationToken);

        Assert.Null(client);
        Assert.Equal("shm is not defined in plugin storage config", error);
    }

    [Theory(DisplayName = "Plugin: acme (client.new) creates acme client properly")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Creates_acme_client_properly(bool dbless)
    {
        var context = AcmeClientConfigs.Runtime(dbless).Context();
        var storage = await AcmeClientConfigs.StorageAsync(context, AcmeClientConfigs.Proper);
        var account = new JsonObject { ["key"] = AcmeKeys.CreateRsa(2048), ["kid"] = "fake kid url" };
        await storage.SetAsync(AcmeAccounts.Name(AcmeClientConfigs.Proper), AcmeClientConfigs.Encode(account), null, TestContext.Current.CancellationToken);

        var (client, error) = await AcmeAccounts.NewClientAsync(context, AcmeClientConfigs.Proper, TestContext.Current.CancellationToken);

        Assert.Null(error);
        Assert.NotNull(client);
    }
}
