namespace WoodRun.Schema.Plugins;

public sealed record PluginSchemaSet(IReadOnlyList<PluginSchema> Plugins)
{
    public static PluginSchemaSet Empty { get; } = new([]);

    public PluginSchemaSet Only(IReadOnlySet<string> names) =>
        new([.. Plugins.Where(plugin => names.Contains(plugin.Name))]);
}
