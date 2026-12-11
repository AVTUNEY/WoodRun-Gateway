using System.Collections.Frozen;

namespace WoodRun.Proxy.Plugins;

internal sealed record PluginEntry(string Name, ConfiguredHandler? Default, FrozenDictionary<string, ConfiguredHandler?>? ByConsumer)
{
    public ConfiguredHandler? Resolve(string? consumerId) =>
        consumerId is not null && ByConsumer is not null && ByConsumer.TryGetValue(consumerId, out var handler) ? handler : Default;
}
