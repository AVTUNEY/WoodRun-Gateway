using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Pdk.Tests.Plugins;

public sealed class PluginCatalogTests
{
    [Fact]
    public void Plugins_run_by_priority_then_by_name_descending()
    {
        var catalog = new PluginCatalog([Plugin("a", 10), Plugin("c", 20), Plugin("b", 10), Plugin("z", 1)]);

        Assert.Equal(["c", "b", "a", "z"], catalog.Plugins.Select(static plugin => plugin.Name));
    }

    [Fact]
    public void Scopes_come_from_fields_that_only_accept_null()
    {
        var schema = new SchemaDefinition
        {
            Name = "scoped",
            Fields = [CommonTypedefs.NoConsumer with { Name = "consumer" }, CommonTypedefs.NoService with { Name = "service" }],
        };

        var scopes = PluginScopes.From(schema);

        Assert.Equal(new PluginScopes(NoRoute: false, NoService: true, NoConsumer: true), scopes);
    }

    [Fact]
    public void Only_keeps_the_named_plugins()
    {
        var catalog = new PluginCatalog([Plugin("a", 1), Plugin("b", 2)]);

        Assert.Equal(["a"], catalog.Only(new HashSet<string> { "a" }).Plugins.Select(static plugin => plugin.Name));
    }

    private static FixedPlugin Plugin(string name, int priority) => new(name, priority);

    private sealed class FixedPlugin(string name, int priority) : IPluginDefinition
    {
        public string Name { get; } = name;

        public int Priority { get; } = priority;

        public SchemaDefinition Schema { get; } = new() { Name = name, Fields = [] };

        public IReadOnlyList<SchemaDefinition> Entities { get; } = [];

        public IPluginHandler Create(PluginSetup setup) => new NoPhases();
    }

    private sealed class NoPhases : IPluginHandler;
}
