using Npgsql;
using WoodRun.Core.Counters;
using WoodRun.Data.Postgres.Connection;

namespace WoodRun.Data.Postgres.Counters;

public sealed class PostgresResponseClusterCounters(PostgresConnector connector) : IClusterCounters
{
    private const string SelectSql = """
        SELECT "value" FROM "response_ratelimiting_metrics"
         WHERE "identifier" = $1 AND "period" = $2 AND "period_date" = TO_TIMESTAMP($3) AT TIME ZONE 'UTC'
           AND "service_id" = $4::uuid AND "route_id" = $5::uuid
        """;

    private const string IncrementSql = """
        INSERT INTO "response_ratelimiting_metrics" ("identifier", "period", "period_date", "service_id", "route_id", "value")
             VALUES ($1, $2, TO_TIMESTAMP($3) AT TIME ZONE 'UTC', $4::uuid, $5::uuid, $6)
        ON CONFLICT ("identifier", "period", "period_date", "service_id", "route_id") DO UPDATE
                SET "value" = "response_ratelimiting_metrics"."value" + EXCLUDED."value"
        """;

    public async Task<long> UsageAsync(ClusterCounterKey key, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(key);
        await using var connection = await connector.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(SelectSql, connection);
        foreach (var value in KeyValues(key))
        {
            command.Parameters.Add(new NpgsqlParameter { Value = value });
        }

        var found = await command.ExecuteScalarAsync(cancellationToken);
        var usage = found is null or DBNull ? 0 : Convert.ToInt64(found, System.Globalization.CultureInfo.InvariantCulture);
        return Math.Max(usage, 0);
    }

    public async Task IncrementAsync(IReadOnlyList<ClusterCounterKey> keys, long value, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(keys);
        if (keys.Count == 0)
        {
            return;
        }

        await using var connection = await connector.OpenAsync(cancellationToken);
        await using var batch = new NpgsqlBatch(connection);
        foreach (var key in keys)
        {
            var command = new NpgsqlBatchCommand(IncrementSql);
            foreach (var keyValue in KeyValues(key))
            {
                command.Parameters.Add(new NpgsqlParameter { Value = keyValue });
            }

            command.Parameters.Add(new NpgsqlParameter { Value = (int)value });
            batch.BatchCommands.Add(command);
        }

        await batch.ExecuteNonQueryAsync(cancellationToken);
    }

    private static object[] KeyValues(ClusterCounterKey key) =>
        [key.Identifier, key.Period, (double)key.PeriodStartSeconds, key.ServiceId, key.RouteId];
}
