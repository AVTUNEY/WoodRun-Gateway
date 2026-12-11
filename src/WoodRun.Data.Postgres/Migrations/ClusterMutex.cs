using System.Globalization;
using Npgsql;
using WoodRun.Data.Postgres.Connection;

namespace WoodRun.Data.Postgres.Migrations;

public sealed class ClusterMutex(PostgresConnector connector, TimeProvider time)
{
    public const double DefaultTtlSeconds = 60;
    private const double FirstWaitStepSeconds = 0.1;
    private const double MaxWaitStepSeconds = 2;
    private const int WaitStepFactor = 3;

    public async Task<(MutexResult Result, T? Value)> RunAsync<T>(string key, MutexOptions options, Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(action);
        var owner = options.Owner ?? Guid.NewGuid().ToString();
        var ttl = options.TtlSeconds ?? DefaultTtlSeconds;
        if (!await InsertAsync(key, ttl, owner, cancellationToken))
        {
            return (options.NoWait ? MutexResult.NotLeader : await WaitAsync(key, ttl, cancellationToken), default);
        }

        T value;
        try
        {
            value = await action(cancellationToken);
        }
        catch
        {
            await RemoveAsync(key, owner, cancellationToken);
            throw;
        }

        if (!options.NoCleanup)
        {
            await RemoveAsync(key, owner, cancellationToken);
        }

        return (MutexResult.Done, value);
    }

    private async Task<MutexResult> WaitAsync(string key, double ttl, CancellationToken cancellationToken)
    {
        var step = FirstWaitStepSeconds;
        var elapsed = 0.0;
        while (elapsed < ttl)
        {
            await Task.Delay(TimeSpan.FromSeconds(step), time, cancellationToken);
            elapsed += step;
            if (elapsed >= ttl)
            {
                break;
            }

            if (!await IsLockedAsync(key, cancellationToken))
            {
                return MutexResult.NotLeader;
            }

            step = Math.Min(step * WaitStepFactor, MaxWaitStepSeconds);
        }

        return MutexResult.TimedOut;
    }

    private async Task<bool> InsertAsync(string key, double ttl, string owner, CancellationToken cancellationToken)
    {
        var expiry = time.GetUtcNow().ToUnixTimeMilliseconds() / 1000.0 + ttl;
        await using var connection = await connector.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await using (var cleanup = new NpgsqlCommand("DELETE FROM locks WHERE ttl < CURRENT_TIMESTAMP AT TIME ZONE 'UTC'", connection, transaction))
        {
            await cleanup.ExecuteNonQueryAsync(cancellationToken);
        }

        await using var insert = new NpgsqlCommand("INSERT INTO locks (key, owner, ttl) VALUES ($1, $2, TO_TIMESTAMP($3::numeric) AT TIME ZONE 'UTC') ON CONFLICT DO NOTHING", connection, transaction);
        insert.Parameters.Add(new NpgsqlParameter { Value = key });
        insert.Parameters.Add(new NpgsqlParameter { Value = owner });
        insert.Parameters.Add(new NpgsqlParameter { Value = Math.Round(expiry, 3).ToString(CultureInfo.InvariantCulture) });
        var inserted = await insert.ExecuteNonQueryAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return inserted == 1;
    }

    private async Task<bool> IsLockedAsync(string key, CancellationToken cancellationToken)
    {
        await using var connection = await connector.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand("SELECT 1 FROM locks WHERE key = $1 AND ttl >= CURRENT_TIMESTAMP AT TIME ZONE 'UTC' LIMIT 1", connection);
        command.Parameters.Add(new NpgsqlParameter { Value = key });
        return await command.ExecuteScalarAsync(cancellationToken) is not null;
    }

    private Task<int> RemoveAsync(string key, string owner, CancellationToken cancellationToken) =>
        connector.ExecuteAsync("DELETE FROM locks WHERE key = $1 AND owner = $2", cancellationToken, new NpgsqlParameter { Value = key }, new NpgsqlParameter { Value = owner });
}
