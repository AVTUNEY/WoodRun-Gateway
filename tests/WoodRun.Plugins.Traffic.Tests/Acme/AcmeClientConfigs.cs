using System.Text.Json.Nodes;
using WoodRun.Core.Lua;
using WoodRun.Pdk.Plugins;
using WoodRun.Plugins.Traffic.Acme;

namespace WoodRun.Plugins.Traffic.Tests.Acme;

internal static class AcmeClientConfigs
{
    public static AcmeConfig Proper { get; } = new()
    {
        AccountEmail = "someone@somedomain.com",
        ApiUri = "http://api.someacme.org",
        Storage = "shm",
        StorageConfig = new AcmeStorageConfig { Shm = new AcmeShmStorageConfig { ShmName = "woodrun" } },
        RenewThresholdDays = 30,
    };

    public static AcmeRuntime Runtime(bool dbless, TimeProvider? time = null) =>
        new(PluginServices.Default with
        {
            TimeProvider = time ?? TimeProvider.System,
            Storage = dbless ? null : new AcmeMemoryEntityStorage(time ?? TimeProvider.System),
        });

    public static async Task<IAcmeStorage> StorageAsync(AcmeContext context, AcmeConfig config)
    {
        var created = await context.StorageAsync(config, TestContext.Current.CancellationToken);
        Assert.Null(created.Error);
        return created.Storage!;
    }

    public static string Encode(JsonObject value) => CjsonText.Encode(value);
}
