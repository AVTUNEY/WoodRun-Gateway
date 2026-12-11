using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Logging.Syslog;

public sealed class SyslogDefinition(string? socketPath = null) : IPluginDefinition
{
    public string Name => SyslogSchema.Name;

    public int Priority => 4;

    public SchemaDefinition Schema => SyslogSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities => [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var writer = new SyslogWriter(socketPath ?? SyslogWriter.DefaultSocket, setup.Services.TimeProvider);
        return new SyslogPlugin(setup.ReadConfig(LoggingJsonContext.Default.SyslogConfig), writer);
    }
}
