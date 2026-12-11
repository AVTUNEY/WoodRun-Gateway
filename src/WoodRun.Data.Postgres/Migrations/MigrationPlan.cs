using WoodRun.Data.Postgres.Connection;

namespace WoodRun.Data.Postgres.Migrations;

internal sealed class MigrationPlan(SchemaMeta meta, PostgresConnector connector, SchemaState state, Action<string> log)
{
    private const string DefaultWorkspace = "default";

    public async Task<MigrationCounts> RunAsync(IReadOnlyList<MigrationSubsystem> subsystems, bool runUp, bool runTeardown, CancellationToken cancellationToken)
    {
        var processed = 0;
        var pending = 0;
        foreach (var subsystem in subsystems)
        {
            log($"migrating {subsystem.Name} on database '{connector.Options.Database}'...");
            if (runUp && await ApplySchemaAsync(subsystem, cancellationToken) is { } error)
            {
                return new MigrationCounts(processed, pending, error);
            }

            foreach (var step in subsystem.Migrations)
            {
                pending += await RecordAsync(subsystem.Name, step, runUp, runTeardown, cancellationToken);
                log($"{subsystem.Name} migrated up to: {step.Name} {(step.HasTeardown && !runTeardown ? "(pending)" : "(executed)")}");
                processed++;
            }
        }

        return new MigrationCounts(processed, Math.Max(pending, 0));
    }

    private async Task<int> RecordAsync(string subsystem, MigrationStep step, bool runUp, bool runTeardown, CancellationToken cancellationToken)
    {
        var pending = 0;
        if (runUp)
        {
            await meta.RecordAsync(subsystem, step.Name, step.HasTeardown ? MigrationRecordState.Pending : MigrationRecordState.Executed, cancellationToken);
            pending += step.HasTeardown ? 1 : 0;
        }

        if (runTeardown && step.HasTeardown)
        {
            await meta.RecordAsync(subsystem, step.Name, MigrationRecordState.Teardown, cancellationToken);
            pending -= 1;
        }

        return pending;
    }

    private async Task<string?> ApplySchemaAsync(MigrationSubsystem subsystem, CancellationToken cancellationToken)
    {
        var known = Contains(state.ExecutedMigrations, subsystem.Name) || Contains(state.PendingMigrations, subsystem.Name) || Contains(state.MissingMigrations, subsystem.Name);
        var complete = MigrationCatalog.All.FirstOrDefault(entry => entry.Name == subsystem.Name)?.Migrations.Count == subsystem.Migrations.Count;
        if (known || !complete)
        {
            return string.Concat(MigrationMessages.StrategyPrefix, "cannot upgrade the '", subsystem.Name,
                "' schema of a database created by an older release; upgrade it with that release's tooling first");
        }

        if (SchemaFiles.Ddl(subsystem.Name) is { } ddl)
        {
            await connector.ExecuteAsync(string.Concat("BEGIN;\n", ddl, "\nCOMMIT;"), cancellationToken);
        }

        if (subsystem.Name == MigrationSubsystem.Core)
        {
            await connector.ExecuteAsync("INSERT INTO workspaces (id, name) VALUES ($1, $2)", cancellationToken,
                new Npgsql.NpgsqlParameter { Value = Guid.NewGuid() }, new Npgsql.NpgsqlParameter { Value = DefaultWorkspace });
        }

        return null;
    }

    private static bool Contains(IReadOnlyList<MigrationSubsystem>? subsystems, string name) =>
        subsystems?.Any(subsystem => subsystem.Name == name) == true;
}
