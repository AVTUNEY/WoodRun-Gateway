using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Plugins;

namespace WoodRun.Host.Hosting;

public sealed class GatewayPlugins
{
    private readonly Func<PluginServices, IReadOnlyList<IPluginDefinition>> _factory;

    public GatewayPlugins(Func<PluginServices, IReadOnlyList<IPluginDefinition>> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
        var definitions = factory(PluginServices.Default);
        Schemas = new([.. definitions.Select(static definition => new PluginSchema(definition.Name, definition.Schema, definition.Entities))]);
        Priorities = definitions.ToDictionary(static definition => definition.Name, static definition => definition.Priority, StringComparer.Ordinal);
    }

    public GatewayPlugins(IReadOnlyList<IPluginDefinition> definitions)
        : this(_ => definitions)
    {
        OwnsDefinitions = false;
    }

    internal bool OwnsDefinitions { get; } = true;

    public static GatewayPlugins Bundled { get; } = new(BundledPlugins.Create);

    public PluginSchemaSet Schemas { get; }

    public IReadOnlyDictionary<string, int> Priorities { get; }

    public IReadOnlyList<IPluginDefinition> Runtime(PluginServices services) => _factory(services);
}
