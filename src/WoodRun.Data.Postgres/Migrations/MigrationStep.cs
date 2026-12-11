namespace WoodRun.Data.Postgres.Migrations;

public sealed record MigrationStep(string Name, bool HasTeardown);
