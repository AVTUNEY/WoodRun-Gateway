namespace WoodRun.Data.Postgres.Migrations;

public enum MutexResult
{
    Done,
    NotLeader,
    TimedOut,
}
