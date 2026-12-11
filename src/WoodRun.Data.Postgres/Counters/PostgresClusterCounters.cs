using Npgsql;
using WoodRun.Core.Counters;
using WoodRun.Data.Postgres.Connection;

namespace WoodRun.Data.Postgres.Counters;

public sealed class PostgresClusterCounters(PostgresConnector connector) : IClusterCounters
{
    private const string SelectSql = """
        SELECT "value" FROM "ratelimiting_metrics"
         WHERE "identifier" = $1 AND "period" = $2 AND "period_date" = TO_TIMESTAMP($3) AT TIME ZONE 'UTC'
           AND "service_id" = $4::uuid AND "route_id" = $5::uuid
           AND ("ttl" IS NULL OR "ttl" >= CURRENT_TIMESTAMP AT TIME ZONE 'UTC')
        """;

    private const string IncrementSql = """
        INSERT INTO "ratelimiting_metrics" ("identifier", "period", "period_date", "service_id", "route_id", "value", "ttl")
             VALUES ($1, $2, TO_TIMESTAMP($3) AT TIME ZONE 'UTC', $4::uuid, $5::uuid, $6, CURRENT_TIMESTAMP AT TIME ZONE 'UTC' + make_interval(secs => $7))
        ON CONFLICT ("identifier", "period", "period_date", "service_id", "route_id") DO UPDATE
                SET "value" = "ratelimiting_metrics"."value" + EXCLUDED."value"
        """;

    public async Task<long> UsageAsync(ClusterCounterKey key, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(key);
        await using var connection = await connector.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(SelectSql, connection);
        AddKey(command, key);
        var value = await command.ExecuteScalarAsync(cancellationToken) is { } found and not DBNull
            ? Convert.ToInt64(found, System.Globalization.CultureInfo.InvariantCulture)
            : 0;
        return Math.Max(value, 0);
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
            command.Parameters.Add(new NpgsqlParameter { Value = key.Identifier });
            command.Parameters.Add(new NpgsqlParameter { Value = key.Period });
            command.Parameters.Add(new NpgsqlParameter { Value = (double)key.PeriodStartSeconds });
            command.Parameters.Add(new NpgsqlParameter { Value = key.ServiceId });
            command.Parameters.Add(new NpgsqlParameter { Value = key.RouteId });
            command.Parameters.Add(new NpgsqlParameter { Value = value });
            command.Parameters.Add(new NpgsqlParameter { Value = (double)key.ExpirationSeconds });
            batch.BatchCommands.Add(command);
        }

        await batch.ExecuteNonQueryAsync(cancellationToken);
    }

    private static void AddKey(NpgsqlCommand command, ClusterCounterKey key)
    {
        command.Parameters.AddWithValue(key.Identifier);
        command.Parameters.AddWithValue(key.Period);
        command.Parameters.AddWithValue((double)key.PeriodStartSeconds);
        command.Parameters.AddWithValue(key.ServiceId);
        command.Parameters.AddWithValue(key.RouteId);
    }
}
