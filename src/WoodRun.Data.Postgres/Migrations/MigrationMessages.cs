namespace WoodRun.Data.Postgres.Migrations;

public static class MigrationMessages
{
    public const string MutexKey = "migrations";
    public const string NotLeader = "aborted: another node is performing database changes";
    public const string NeedsBootstrap = "Database needs bootstrapping.\n\nTo start a new installation from scratch, run 'woodrun migrations bootstrap'.\n\n";
    public const string UpToDate = "Database is up-to-date";
    public const string HasPending = "Database has pending migrations; run 'woodrun migrations finish'";
    public const string NewAvailable = "New migrations available; run 'woodrun migrations up' to proceed";
    public const string StrategyPrefix = "[PostgreSQL error] ";
}
