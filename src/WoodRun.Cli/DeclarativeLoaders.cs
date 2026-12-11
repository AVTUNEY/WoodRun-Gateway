using WoodRun.Configuration;
using WoodRun.Core;
using WoodRun.Declarative.Loading;
using WoodRun.Router.Validation;
using WoodRun.Schema.Entities;
using WoodRun.Schema.Plugins;

namespace WoodRun.Cli;

public static class DeclarativeLoaders
{
    private const string ExpressionsFlavor = "expressions";
    private const string TraditionalFlavor = "traditional";

    public static DeclarativeConfigLoader For(WoodRunConfiguration? configuration, PluginSchemaSet? plugins = null) => new(new DeclarativeLoaderOptions
    {
        Schemas = new EntitySchemaOptions
        {
            RouterFlavor = Flavor(configuration?.Runtime.RouterFlavor),
            RouteSyntax = new AtcRouteSyntaxValidator(EntitySchemaOptions.Default.RouteSyntax),
            Plugins = Loaded(plugins ?? PluginSchemaSet.Empty, configuration),
        },
    });

    private static PluginSchemaSet Loaded(PluginSchemaSet plugins, WoodRunConfiguration? configuration) =>
        configuration is null ? plugins : plugins.Only(configuration.LoadedPlugins);

    public static RouterFlavor Flavor(string? name) => name switch
    {
        ExpressionsFlavor => RouterFlavor.Expressions,
        TraditionalFlavor => RouterFlavor.Traditional,
        _ => RouterFlavor.TraditionalCompatible,
    };
}
