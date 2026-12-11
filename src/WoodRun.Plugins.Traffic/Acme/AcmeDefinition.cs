using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Traffic.Acme;

public sealed class AcmeDefinition(PluginServices services) : IPluginDefinition, IConfigurablePlugin
{
    private static readonly TimeSpan _renewInterval = TimeSpan.FromSeconds(AcmeRenewal.DaySeconds);

    private readonly Lock _timerLock = new();
    private ITimer? _renewTimer;

    public string Name => AcmeSchema.Name;

    public int Priority => 1705;

    public SchemaDefinition Schema => AcmeSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities { get; } = [AcmeStorageEntitySchema.Definition];

    internal AcmeRuntime Runtime { get; } = new(services);

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        Runtime.Snapshot = setup.Snapshot;
        var config = setup.ReadConfig(TrafficJsonContext.Default.AcmeConfig);
        return new AcmePlugin(config, Runtime, AcmeDomains.Build(config.Domains));
    }

    public void Configure(IReadOnlyList<IPluginHandler> handlers)
    {
        ArgumentNullException.ThrowIfNull(handlers);
        Runtime.Current = handlers.OfType<AcmePlugin>().FirstOrDefault()?.Config;
        lock (_timerLock)
        {
            _renewTimer ??= Runtime.Time.CreateTimer(static state => _ = ((AcmeDefinition)state!).RenewAsync(), this, _renewInterval, _renewInterval);
        }
    }

    internal async Task RenewAsync()
    {
        await Task.Yield();
        if (Runtime.Current is not { } config)
        {
            return;
        }

        AcmeLog.RenewStarted(Runtime.Logger);
        try
        {
            await AcmeRenewal.RenewStorageAsync(Runtime.Context(), config, CancellationToken.None);
        }
        catch (Exception exception) when (exception is IOException or HttpRequestException or System.Security.Cryptography.CryptographicException or InvalidOperationException)
        {
            AcmeLog.BackgroundFailed(Runtime.Logger, exception.Message);
        }
    }
}
