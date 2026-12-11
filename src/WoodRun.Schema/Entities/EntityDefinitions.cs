using WoodRun.Schema.Definitions;
using WoodRun.Schema.Entities.CaCertificates;
using WoodRun.Schema.Entities.Certificates;
using WoodRun.Schema.Entities.ClusteringDataPlanes;
using WoodRun.Schema.Entities.Consumers;
using WoodRun.Schema.Entities.Keys;
using WoodRun.Schema.Entities.KeySets;
using WoodRun.Schema.Entities.Parameters;
using WoodRun.Schema.Entities.Plugins;
using WoodRun.Schema.Entities.Routes;
using WoodRun.Schema.Entities.Services;
using WoodRun.Schema.Entities.Snis;
using WoodRun.Schema.Entities.Tags;
using WoodRun.Schema.Entities.Targets;
using WoodRun.Schema.Entities.Upstreams;
using WoodRun.Schema.Entities.Vaults;
using WoodRun.Schema.Entities.Workspaces;

namespace WoodRun.Schema.Entities;

internal static class EntityDefinitions
{
    public static IReadOnlyList<EntityRegistration> Create(EntitySchemaOptions options) =>
    [
        .. Core(options),
        .. options.Plugins.Plugins.SelectMany(static plugin => plugin.Entities).Select(EntityRegistration.Plain),
    ];

    private static IReadOnlyList<EntityRegistration> Core(EntitySchemaOptions options) =>
    [
        EntityRegistration.Plain(WorkspacesDefinition.Definition),
        EntityRegistration.Plain(ConsumersDefinition.Definition),
        EntityRegistration.Plain(CertificatesDefinition.Definition),
        EntityRegistration.Plain(ServicesDefinition.Definition),
        new EntityRegistration(
            RoutesDefinition.Create(options.RouterFlavor, options.RouteSyntax),
            RouteSubschemas.Create(options.RouterFlavor, options.RouteSyntax)),
        EntityRegistration.Plain(SnisDefinition.Definition),
        EntityRegistration.Plain(UpstreamsDefinition.Definition),
        EntityRegistration.Plain(TargetsDefinition.Definition),
        new EntityRegistration(PluginsDefinition.Definition, [.. options.Plugins.Plugins.Select(static plugin => KeyValuePair.Create(plugin.Name, plugin.Config))]),
        EntityRegistration.Plain(TagsDefinition.Definition),
        EntityRegistration.Plain(CaCertificatesDefinition.Create(options.Environment.TimeProvider)),
        EntityRegistration.Plain(ClusteringDataPlanesDefinition.Definition),
        EntityRegistration.Plain(ParametersDefinition.Definition),
        new EntityRegistration(VaultsDefinition.Create(options.LoadedVaults), VaultSubschemas(options.LoadedVaults)),
        EntityRegistration.Plain(KeySetsDefinition.Definition),
        EntityRegistration.Plain(KeysDefinition.Definition),
    ];

    private static IReadOnlyList<KeyValuePair<string, SchemaDefinition>> VaultSubschemas(IReadOnlyList<string> loadedVaults) =>
        loadedVaults.Contains(EnvVaultDefinition.Name, StringComparer.Ordinal)
            ? [new(EnvVaultDefinition.Name, EnvVaultDefinition.Definition)]
            : [];
}
