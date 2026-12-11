using System.Collections.Frozen;

namespace WoodRun.Pdk.Plugins;

public sealed class PluginCatalog
{
    private readonly FrozenDictionary<string, LoadedPlugin> _byName;

    public PluginCatalog(IEnumerable<IPluginDefinition> definitions)
    {
        ArgumentNullException.ThrowIfNull(definitions);
        var loaded = definitions.Select(static definition => new LoadedPlugin(definition, PluginScopes.From(definition.Schema))).ToList();
        loaded.Sort(PluginOrder.Instance);
        Plugins = loaded;
        _byName = loaded.ToFrozenDictionary(static plugin => plugin.Definition.Name, StringComparer.Ordinal);
    }

    public static PluginCatalog Empty { get; } = new([]);

    public IReadOnlyList<LoadedPlugin> Plugins { get; }

    public LoadedPlugin? Find(string name) => _byName.GetValueOrDefault(name);

    public PluginCatalog Only(IReadOnlySet<string> names) =>
        new(Plugins.Where(plugin => names.Contains(plugin.Definition.Name)).Select(static plugin => plugin.Definition));
}
