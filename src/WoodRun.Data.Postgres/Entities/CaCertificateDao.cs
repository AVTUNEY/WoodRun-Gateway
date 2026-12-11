using System.Text.Json.Nodes;
using WoodRun.Data.Postgres.Connection;
using WoodRun.Data.Postgres.Dao;
using WoodRun.Data.Postgres.Strategy;
using WoodRun.Schema.Errors;

namespace WoodRun.Data.Postgres.Entities;

public sealed class CaCertificateDao(IEntityDao inner, PostgresConnector connector) : EntityDaoDecorator(inner)
{
    public const string EntityName = "ca_certificates";

    private const string ReferencingEntity = "services";
    private const string ReferencingSql = "SELECT id FROM services WHERE $1::uuid = ANY(ca_certificates) LIMIT 1";
    private const string IdField = "id";

    public override async Task<DataResult<bool>> DeleteAsync(JsonObject primaryKey, DaoOptions options, CancellationToken cancellationToken)
    {
        var id = primaryKey[IdField] is JsonValue value && value.TryGetValue<string>(out var text) ? text : "";
        var referencing = await RawQuery.RowsAsync(connector, ReferencingSql, [id], cancellationToken);
        if (referencing.Error is { } error)
        {
            return DataResults.Fail<bool>(error);
        }

        if (referencing.Value is [var service, ..])
        {
            var message = $"ca certificate {id} is still referenced by {ReferencingEntity} (id = {service[IdField]?.GetValue<string>()})";
            return DataResults.Fail<bool>(DaoError.ReferencedByOthers(message));
        }

        return await Inner.DeleteAsync(primaryKey, options, cancellationToken);
    }
}
