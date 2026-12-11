using Npgsql;
using WoodRun.Data.Postgres.Connection;
using WoodRun.Data.Postgres.Dao;

namespace WoodRun.Data.Postgres.Maintenance;

public sealed class TtlCleanup(PostgresConnector connector, IReadOnlyList<string> tables)
{
    public const string ClusterEventsTable = "cluster_events";

    private const int BatchSize = 50000;
    private const string TtlColumn = "\"ttl\"";
    private const string ExpireAtColumn = "\"expire_at\"";
    private const string ServerTimeSql = "SELECT EXTRACT(EPOCH FROM CURRENT_TIMESTAMP AT TIME ZONE 'UTC')";

    public static TtlCleanup For(PostgresConnector connector, DaoRegistry daos, IEnumerable<string> entities)
    {
        ArgumentNullException.ThrowIfNull(daos);
        var tables = entities.Where(daos.Contains)
            .Select(name => daos[name].Schema)
            .Where(static schema => schema.Definition.Ttl)
            .Select(static schema => schema.Definition.TableName ?? schema.Name!)
            .Prepend(ClusterEventsTable)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        return new TtlCleanup(connector, tables);
    }

    public IReadOnlyList<string> Tables => tables;

    public async Task<long> RunAsync(CancellationToken cancellationToken)
    {
        await using var connection = await connector.OpenAsync(cancellationToken);
        var end = await ServerTimeAsync(connection, cancellationToken);
        var deleted = 0L;
        foreach (var table in tables)
        {
            deleted += await CleanTableAsync(connection, table, end, cancellationToken);
        }

        return deleted;
    }

    private static async Task<long> CleanTableAsync(NpgsqlConnection connection, string table, object end, CancellationToken cancellationToken)
    {
        var column = table == ClusterEventsTable ? ExpireAtColumn : TtlColumn;
        var name = "\"" + table.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
        var sql = $"WITH rows AS (SELECT ctid FROM {name} WHERE {column} < TO_TIMESTAMP($1) AT TIME ZONE 'UTC' ORDER BY {column} LIMIT {BatchSize} FOR UPDATE SKIP LOCKED) DELETE FROM {name} WHERE ctid IN (TABLE rows)";
        var total = 0L;
        while (true)
        {
            await using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue(end);
            var affected = await command.ExecuteNonQueryAsync(cancellationToken);
            total += affected;
            if (affected < BatchSize)
            {
                return total;
            }
        }
    }

    private static async Task<object> ServerTimeAsync(NpgsqlConnection connection, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(ServerTimeSql, connection);
        return (await command.ExecuteScalarAsync(cancellationToken))!;
    }
}
