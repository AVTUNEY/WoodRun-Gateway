using System.Collections.Concurrent;
using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Logging.FileLog;

public sealed class FileLogDefinition : IPluginDefinition
{
    private readonly ConcurrentDictionary<string, FileLogWriter> _writers = new(StringComparer.Ordinal);

    public string Name => FileLogSchema.Name;

    public int Priority => 9;

    public SchemaDefinition Schema => FileLogSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities => [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var config = setup.ReadConfig(LoggingJsonContext.Default.FileLogConfig);
        return new FileLogPlugin(config, _writers.GetOrAdd(config.Path, static path => new FileLogWriter(path)));
    }
}
