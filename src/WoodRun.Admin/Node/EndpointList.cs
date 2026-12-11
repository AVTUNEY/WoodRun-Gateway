using System.Text.RegularExpressions;
using WoodRun.Admin.Entities;

namespace WoodRun.Admin.Node;

internal static partial class EndpointList
{
    private static readonly string[] _fixedPaths =
    [
        "/", "/status", "/config", "/endpoints", "/plugins/enabled", "/plugins/schema/{name}",
        "/clustering/data-planes", "/clustering/status",
        "/schemas/{name}", "/schemas/{db_entity_name}/validate", "/schemas/plugins/{name}", "/schemas/plugins/validate",
        "/schemas/vaults/{name}", "/schemas/vaults/validate", "/schemas/filters/{name}",
        "/upstreams/{upstreams}/targets/all", "/upstreams/{upstreams}/health",
        "/upstreams/{upstreams}/targets/{targets}/healthy", "/upstreams/{upstreams}/targets/{targets}/unhealthy",
        "/upstreams/{upstreams}/targets/{targets}/{address}/healthy", "/upstreams/{upstreams}/targets/{targets}/{address}/unhealthy",
    ];

    public static IReadOnlyList<string> For(GatewayNode node)
    {
        var paths = new HashSet<string>(_fixedPaths, StringComparer.Ordinal);
        foreach (var entity in node.Catalog.All)
        {
            AddEntity(paths, node.Catalog, entity);
        }

        foreach (var extension in node.Extensions.Where(static extension => extension.OnAdmin))
        {
            paths.Add(Parameter().Replace(extension.Path, "{$1}"));
        }

        return [.. paths.OrderBy(static path => path.Replace('/', '\0'), StringComparer.Ordinal)];
    }

    private static void AddEntity(HashSet<string> paths, EntityCatalog catalog, AdminEntity entity)
    {
        var item = $"/{entity.CollectionName}/{{{entity.Name}}}";
        paths.Add($"/{entity.CollectionName}");
        paths.Add(item);
        foreach (var field in entity.ForeignFields)
        {
            if (catalog.FindByName(field.Reference!) is not { } parent)
            {
                continue;
            }

            var parentItem = $"/{parent.CollectionName}/{{{parent.Name}}}";
            paths.Add($"{item}/{field.Name}");
            paths.Add($"{parentItem}/{entity.NestedCollectionName}");
            paths.Add($"{parentItem}/{entity.NestedCollectionName}/{{{entity.Name}}}");
        }
    }

    [GeneratedRegex(":([^/:]+)")]
    private static partial Regex Parameter();
}
