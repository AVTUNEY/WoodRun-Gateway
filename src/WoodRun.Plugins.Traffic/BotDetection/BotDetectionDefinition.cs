using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Traffic.BotDetection;

public sealed class BotDetectionDefinition : IPluginDefinition
{
    public string Name => BotDetectionSchema.Name;

    public int Priority => 2500;

    public SchemaDefinition Schema => BotDetectionSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities => [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var config = setup.ReadConfig(TrafficJsonContext.Default.BotDetectionConfig);
        return new BotDetectionPlugin(new BotDetectionCache(BotDetectionRules.From(config)));
    }
}
