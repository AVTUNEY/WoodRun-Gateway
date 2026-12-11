using Npgsql;
using WoodRun.Data.Postgres.Connection;

namespace WoodRun.Data.Postgres.Migrations;

public sealed class MigrationRunner(PostgresConnector connector, IReadOnlyList<MigrationSubsystem> catalog, TimeProvider time, Action<string> log)
{
    private readonly SchemaMeta _meta = new(connector);
    private readonly ClusterMutex _mutex = new(connector, time);

    public async Task<SchemaState> StateAsync(CancellationToken cancellationToken) =>
        SchemaState.From(catalog, await _meta.ReadAsync(cancellationToken));

    public async Task<MigrationResult> BootstrapAsync(double? lockTtl, CancellationToken cancellationToken)
    {
        var state = await StateAsync(cancellationToken);
        if (!state.NeedsBootstrap)
        {
            log("Database already bootstrapped");
            return MigrationResult.Ok;
        }

        log("Bootstrapping database...");
        await _meta.BootstrapAsync(cancellationToken);
        return await WithMutexAsync(lockTtl, async token =>
        {
            var result = await RunAsync(state.NewMigrations ?? [], runUp: true, runTeardown: true, token);
            if (result.Succeeded)
            {
                log(MigrationMessages.UpToDate);
            }

            return result;
        }, cancellationToken);
    }

    public async Task<MigrationResult> UpAsync(double? lockTtl, CancellationToken cancellationToken)
    {
        var state = await StateAsync(cancellationToken);
        if (state.NeedsBootstrap)
        {
            return MigrationResult.Fail("Cannot run migrations: " + MigrationMessages.NeedsBootstrap);
        }

        if (state.PendingMigrations is not null)
        {
            return MigrationResult.Fail(MigrationMessages.HasPending);
        }

        return await WithMutexAsync(lockTtl, async token =>
        {
            var current = await StateAsync(token);
            if (current.NewMigrations is null)
            {
                log("Database is already up-to-date");
                return MigrationResult.Ok;
            }

            var result = await RunAsync(current.NewMigrations, runUp: true, runTeardown: false, token);
            if (result.Succeeded && (await StateAsync(token)).PendingMigrations is not null)
            {
                log("\nDatabase has pending migrations; run 'woodrun migrations finish' when ready");
            }

            return result;
        }, cancellationToken);
    }

    public async Task<MigrationResult> FinishAsync(double? lockTtl, CancellationToken cancellationToken)
    {
        if ((await StateAsync(cancellationToken)).NeedsBootstrap)
        {
            return MigrationResult.Fail("Cannot run migrations: " + MigrationMessages.NeedsBootstrap);
        }

        return await WithMutexAsync(lockTtl, async token =>
        {
            var state = await StateAsync(token);
            if (state.PendingMigrations is not null)
            {
                var result = await RunAsync(state.PendingMigrations, runUp: false, runTeardown: true, token);
                if (!result.Succeeded)
                {
                    return result;
                }

                state = await StateAsync(token);
            }

            log(state.NewMigrations is not null ? "\n" + MigrationMessages.NewAvailable : "No pending migrations to finish");
            return MigrationResult.Ok;
        }, cancellationToken);
    }

    public async Task<bool> ResetAsync(double? lockTtl, CancellationToken cancellationToken)
    {
        if ((await StateAsync(cancellationToken)).NeedsBootstrap)
        {
            log("Database not bootstrapped, nothing to reset");
            return false;
        }

        var options = new MutexOptions { TtlSeconds = lockTtl, NoWait = true, NoCleanup = true };
        MutexResult result;
        try
        {
            (result, _) = await _mutex.RunAsync(MigrationMessages.MutexKey, options, async token =>
            {
                await ResetSchemaAsync(token);
                return true;
            }, cancellationToken);
        }
        catch (PostgresException exception)
        {
            log(string.Concat("[error] ", MigrationMessages.StrategyPrefix, exception.MessageText, " - retrying without cluster lock"));
            await ResetSchemaAsync(cancellationToken);
            return true;
        }

        if (result != MutexResult.Done)
        {
            log(MigrationMessages.NotLeader);
            return false;
        }

        return true;
    }

    private async Task ResetSchemaAsync(CancellationToken cancellationToken)
    {
        log("Resetting database...");
        await _meta.ResetAsync(cancellationToken);
        log("Database successfully reset");
    }

    private async Task<MigrationResult> WithMutexAsync(double? lockTtl, Func<CancellationToken, Task<MigrationResult>> action, CancellationToken cancellationToken)
    {
        var options = new MutexOptions { TtlSeconds = lockTtl, NoWait = true };
        try
        {
            var (result, value) = await _mutex.RunAsync(MigrationMessages.MutexKey, options, action, cancellationToken);
            switch (result)
            {
                case MutexResult.Done:
                    return value!;
                case MutexResult.TimedOut:
                    return MigrationResult.Fail(MigrationMessages.StrategyPrefix + "timeout");
                default:
                    log(MigrationMessages.NotLeader);
                    return MigrationResult.Ok;
            }
        }
        catch (PostgresException exception)
        {
            return MigrationResult.Fail(MigrationMessages.StrategyPrefix + exception.MessageText);
        }
    }

    private async Task<MigrationResult> RunAsync(IReadOnlyList<MigrationSubsystem> subsystems, bool runUp, bool runTeardown, CancellationToken cancellationToken)
    {
        var plan = new MigrationPlan(_meta, connector, await StateAsync(cancellationToken), log);
        var counts = await plan.RunAsync(subsystems, runUp, runTeardown, cancellationToken);
        if (counts.Error is { } error)
        {
            return MigrationResult.Fail(error);
        }

        log(counts.Processed > 1 ? $"{counts.Processed} migrations processed" : $"{counts.Processed} migration processed");
        if (counts.Processed - counts.Pending > 0)
        {
            log($"{counts.Processed - counts.Pending} executed");
        }

        if (counts.Pending > 0)
        {
            log($"{counts.Pending} pending");
        }

        return MigrationResult.Ok;
    }
}
