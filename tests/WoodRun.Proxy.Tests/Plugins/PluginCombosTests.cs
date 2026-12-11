using WoodRun.Pdk.Plugins;
using WoodRun.Proxy.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Proxy.Tests.Plugins;

public sealed class PluginCombosTests
{
    private static readonly string[] _keys = ["r:s:c", "r::c", ":s:c", "r:s:", "::c", "r::", ":s:", "::"];

    [Theory(DisplayName = "PluginsIterator.lookup_cfg")]
    [InlineData("r", "s", "c", "r:s:c")]
    [InlineData("r", null, "c", "r::c")]
    [InlineData(null, "s", "c", ":s:c")]
    [InlineData("r", "s", null, "r:s:")]
    [InlineData(null, null, "c", "::c")]
    [InlineData("r", null, null, "r::")]
    [InlineData(null, "s", null, ":s:")]
    [InlineData(null, null, null, "::")]
    public void Returns_the_most_specific_configuration(string? route, string? service, string? consumer, string expected)
    {
        var combos = AllCombos(new PluginScopes(false, false, false));

        Assert.Equal(expected, ((Tagged)combos.Lookup(route, service, consumer)!.Handler).Key);
    }

    [Fact]
    public void A_no_consumer_plugin_ignores_the_consumer()
    {
        var combos = AllCombos(new PluginScopes(NoRoute: false, NoService: false, NoConsumer: true));

        Assert.Equal("r:s:", ((Tagged)combos.Lookup("r", "s", "c")!.Handler).Key);
    }

    [Fact]
    public void Lookup_falls_back_to_nothing_without_a_global_config()
    {
        var combos = new PluginCombos(new LoadedPlugin(new Named(), new PluginScopes(false, false, false)));
        combos.Add("r", null, null, new Tagged("r::"));

        Assert.Null(combos.Lookup("other", "s", null));
    }

    private static PluginCombos AllCombos(PluginScopes scopes)
    {
        var combos = new PluginCombos(new LoadedPlugin(new Named(), scopes));
        foreach (var key in _keys)
        {
            var parts = key.Split(':');
            combos.Add(Part(parts[0]), Part(parts[1]), Part(parts[2]), new Tagged(key));
        }

        return combos;
    }

    private static string? Part(string text) => text.Length == 0 ? null : text;

    private sealed record Tagged(string Key) : IPluginHandler;

    private sealed class Named : IPluginDefinition
    {
        public string Name => "named";

        public int Priority => 1;

        public SchemaDefinition Schema { get; } = new() { Name = "named", Fields = [] };

        public IReadOnlyList<SchemaDefinition> Entities { get; } = [];

        public IPluginHandler Create(PluginSetup setup) => new Tagged("::");
    }
}
