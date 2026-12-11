using System.Text.Json.Nodes;
using WoodRun.Admin.Node;
using WoodRun.Declarative.Errors;
using WoodRun.Declarative.Loading;
using WoodRun.Declarative.Snapshots;

namespace WoodRun.Admin.Configuration;

internal sealed class ConfigApplier(GatewayNode node)
{
    private const string WorkspacesEntity = "workspaces";
    private const string WorkspaceIdField = "ws_id";

    public ConfigApplyResult Apply(JsonObject table, string? hash, bool flattenErrors)
    {
        var result = node.Loader.ParseTable(table, hash);
        if (result.Configuration is not { } configuration)
        {
            var error = flattenErrors && result.Input is not null
                ? node.Loader.CreateFlattenedError(result.Errors!, result.Input)
                : DeclarativeError.Create(result.Errors!);
            return ConfigApplyResult.Invalid(error.ToJson());
        }

        node.Snapshots.Swap(ConfigSnapshotBuilder.Build(configuration, node.Loader.Entities, node.Vaults));
        return ConfigApplyResult.Loaded(SanitizedEntities(configuration));
    }

    private static JsonObject SanitizedEntities(DeclarativeConfiguration configuration)
    {
        var output = new JsonObject();
        foreach (var (entityName, rows) in configuration.Entities)
        {
            if (entityName == WorkspacesEntity)
            {
                continue;
            }

            var entities = new JsonObject();
            foreach (var (id, row) in rows)
            {
                var entity = row.DeepClone().AsObject();
                entity.Remove(WorkspaceIdField);
                entities[id] = entity;
            }

            output[entityName] = entities;
        }

        return output;
    }
}
