using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Logging.Loggly;

public sealed class LogglyDefinition : IPluginDefinition
{
    private readonly DatagramSender _sender = new();

    public string Name => LogglySchema.Name;

    public int Priority => 6;

    public SchemaDefinition Schema => LogglySchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities => [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        return new LogglyPlugin(setup.ReadConfig(LoggingJsonContext.Default.LogglyConfig), setup.Services, _sender, setup.Services.LoggerFactory.CreateLogger(Name));
    }
}
