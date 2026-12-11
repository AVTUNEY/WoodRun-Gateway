using System.Text.Json.Nodes;
using WoodRun.Data.Postgres.Migrations;

namespace WoodRun.Cli.Commands;

internal static class MigrationsListing
{
    public static int Print(SchemaState state, Action<string> log)
    {
        if (state.NeedsBootstrap)
        {
            log(MigrationMessages.NeedsBootstrap);
            return MigrationsCommand.ExitCodeFor(state);
        }

        var separator = "";
        if (state.ExecutedMigrations is { } executed)
        {
            log("Executed migrations:\n" + SchemaState.Describe(executed));
            separator = "\n";
        }

        if (state.PendingMigrations is { } pending)
        {
            log(separator + "Pending migrations:\n" + SchemaState.Describe(pending));
            separator = "\n";
        }

        if (state.NewMigrations is { } fresh)
        {
            log(separator + "New migrations available:\n" + SchemaState.Describe(fresh));
        }

        LogNextStep(state, log);
        return MigrationsCommand.ExitCodeFor(state);
    }

    public static string Json(SchemaState state)
    {
        var json = new JsonObject { ["needs_bootstrap"] = state.NeedsBootstrap };
        Add(json, "executed_migrations", state.ExecutedMigrations);
        Add(json, "pending_migrations", state.PendingMigrations);
        Add(json, "missing_migrations", state.MissingMigrations);
        Add(json, "new_migrations", state.NewMigrations);
        return json.ToJsonString();
    }

    private static void LogNextStep(SchemaState state, Action<string> log)
    {
        if (state.PendingMigrations is not null && state.NewMigrations is not null)
        {
            log("");
            log("[warn] Database has pending migrations from a previous upgrade, and new migrations from this upgrade (version " + Core.ProductVersion.Current + ")");
            log("\nRun 'woodrun migrations finish' when ready to complete pending migrations (postgres database will be incompatible with the previous version)");
        }
        else if (state.PendingMigrations is not null)
        {
            log("\nRun 'woodrun migrations finish' when ready");
        }
        else if (state.NewMigrations is not null)
        {
            log("\nRun 'woodrun migrations up' to proceed");
        }
    }

    private static void Add(JsonObject json, string name, IReadOnlyList<MigrationSubsystem>? subsystems)
    {
        if (subsystems is null)
        {
            return;
        }

        var array = new JsonArray();
        foreach (var subsystem in subsystems)
        {
            var names = new JsonArray();
            foreach (var step in subsystem.Migrations)
            {
                names.Add((JsonNode?)JsonValue.Create(step.Name));
            }

            array.Add((JsonNode?)new JsonObject { ["subsystem"] = subsystem.Name, ["namespace"] = subsystem.Namespace, ["migrations"] = names });
        }

        json[name] = array;
    }
}
