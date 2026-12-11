namespace WoodRun.Data.Postgres.Migrations;

public sealed record SchemaMetaRow(string Subsystem, string? LastExecuted, IReadOnlyList<string> Executed, IReadOnlyList<string> Pending);
