using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Logging.UdpLog;

public sealed class UdpLogDefinition : IPluginDefinition
{
    private readonly DatagramSender _sender = new();

    public string Name => UdpLogSchema.Name;

    public int Priority => 8;

    public SchemaDefinition Schema => UdpLogSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities => [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        return new UdpLogPlugin(setup.ReadConfig(LoggingJsonContext.Default.UdpLogConfig), _sender, setup.Services, setup.Services.LoggerFactory.CreateLogger(Name));
    }
}
