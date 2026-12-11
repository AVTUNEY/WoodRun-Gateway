namespace WoodRun.Data.Postgres.Migrations;

internal sealed record MigrationCounts(int Processed, int Pending, string? Error = null);
