using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using WoodRun.Core.Entities;
using WoodRun.Core.Snapshots;

namespace WoodRun.Pdk.Plugins;

public sealed class PluginSetup(PluginInstance instance, ConfigSnapshot snapshot, PluginServices services, SharedPluginData shared)
{
    public PluginInstance Instance { get; } = instance;

    public ConfigSnapshot Snapshot { get; } = snapshot;

    public PluginServices Services { get; } = services;

    public T ReadConfig<T>(JsonTypeInfo<T> typeInfo) =>
        Instance.Config.Deserialize(typeInfo) ?? throw new InvalidOperationException($"plugin '{Instance.Name}' has no config");

    public T Shared<T>(string key, Func<ConfigSnapshot, T> build)
        where T : class => shared.GetOrAdd(key, Snapshot, build);
}
