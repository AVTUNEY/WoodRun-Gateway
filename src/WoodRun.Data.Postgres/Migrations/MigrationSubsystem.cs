namespace WoodRun.Data.Postgres.Migrations;

public sealed record MigrationSubsystem(string Name, IReadOnlyList<MigrationStep> Migrations)
{
    public const string Core = "core";

    public string Namespace => Name == Core ? "woodrun.db.migrations.core" : string.Concat("woodrun.plugins.", Name, ".migrations");
}
