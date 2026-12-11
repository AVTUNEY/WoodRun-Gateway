using WoodRun.Core;
using WoodRun.Core.Routing;
using WoodRun.Schema.Entities.Routes;
using WoodRun.Schema.Entities.Vaults;
using WoodRun.Schema.Plugins;

namespace WoodRun.Schema.Entities;

public sealed record EntitySchemaOptions
{
    public static EntitySchemaOptions Default { get; } = new();

    public RouterFlavor RouterFlavor { get; init; } = RouterFlavor.TraditionalCompatible;

    public IRouteSyntaxValidator RouteSyntax { get; init; } = DotNetRouteSyntaxValidator.Instance;

    public SchemaEnvironment Environment { get; init; } = SchemaEnvironment.Default;

    public IReadOnlyList<string> LoadedVaults { get; init; } = VaultsDefinition.BundledVaults;

    public PluginSchemaSet Plugins { get; init; } = PluginSchemaSet.Empty;
}
