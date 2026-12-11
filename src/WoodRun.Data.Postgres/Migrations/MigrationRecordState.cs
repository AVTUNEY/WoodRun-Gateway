namespace WoodRun.Data.Postgres.Migrations;

public enum MigrationRecordState
{
    Executed,
    Pending,
    Teardown,
}
