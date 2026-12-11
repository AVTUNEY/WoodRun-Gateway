using System.Collections.Concurrent;
using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Logging.TcpLog;

public sealed class TcpLogDefinition : IPluginDefinition
{
    private readonly ConcurrentDictionary<TcpLogConfig, TcpLogWriter> _writers = new();

    public string Name => TcpLogSchema.Name;

    public int Priority => 7;

    public SchemaDefinition Schema => TcpLogSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities => [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var config = setup.ReadConfig(LoggingJsonContext.Default.TcpLogConfig);
        var logger = setup.Services.LoggerFactory.CreateLogger(Name);
        return new TcpLogPlugin(_writers.GetOrAdd(config, configured => new TcpLogWriter(configured, logger)));
    }
}
