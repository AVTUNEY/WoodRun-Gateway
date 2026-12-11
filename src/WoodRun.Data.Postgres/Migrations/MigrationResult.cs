namespace WoodRun.Data.Postgres.Migrations;

public sealed record MigrationResult(bool Succeeded, string? Error = null)
{
    public static MigrationResult Ok { get; } = new(true);

    public static MigrationResult Fail(string error) => new(false, error);
}
