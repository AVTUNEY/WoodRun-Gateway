using System.Text.Json.Nodes;
using WoodRun.Data.Postgres.Dao;
using WoodRun.Data.Postgres.Strategy;

namespace WoodRun.Data.Postgres.Entities;

public sealed class PluginDao(IEntityDao inner, IEntityDao routes) : EntityDaoDecorator(inner)
{
    public const string EntityName = "plugins";

    private const string ProtocolsField = "protocols";
    private const string ServiceField = "service";
    private const string RouteField = "route";

    private readonly PluginProtocols _protocols = new(routes);

    public override async Task<DataResult<JsonObject>> InsertAsync(JsonObject entity, DaoOptions options, CancellationToken cancellationToken) =>
        await _protocols.CheckAsync(entity, cancellationToken) is { } error
            ? DataResults.Fail<JsonObject>(error)
            : await Inner.InsertAsync(entity, options, cancellationToken);

    public override async Task<DataResult<JsonObject>> UpsertAsync(JsonObject primaryKey, JsonObject entity, DaoOptions options, CancellationToken cancellationToken) =>
        await _protocols.CheckAsync(entity, cancellationToken) is { } error
            ? DataResults.Fail<JsonObject>(error)
            : await Inner.UpsertAsync(primaryKey, entity, options, cancellationToken);

    public override async Task<DataResult<JsonObject>> UpdateAsync(JsonObject primaryKey, JsonObject entity, DaoOptions options, CancellationToken cancellationToken)
    {
        var protocols = entity.ContainsKey(ProtocolsField);
        var service = entity.ContainsKey(ServiceField);
        var route = entity.ContainsKey(RouteField);
        if (protocols || service || route)
        {
            if ((protocols && !route) || (service && !protocols) || (route && !protocols))
            {
                await FillFromStoredAsync(primaryKey, entity, options, cancellationToken);
            }

            if (await _protocols.CheckAsync(entity, cancellationToken) is { } error)
            {
                return DataResults.Fail<JsonObject>(error);
            }
        }

        return await Inner.UpdateAsync(primaryKey, entity, options, cancellationToken);
    }

    private async Task FillFromStoredAsync(JsonObject primaryKey, JsonObject entity, DaoOptions options, CancellationToken cancellationToken)
    {
        if ((await Inner.SelectAsync(primaryKey, options, cancellationToken)).Value is not { } stored)
        {
            return;
        }

        foreach (var field in new[] { ProtocolsField, ServiceField, RouteField })
        {
            if (!entity.ContainsKey(field))
            {
                entity[field] = stored[field]?.DeepClone();
            }
        }
    }
}
