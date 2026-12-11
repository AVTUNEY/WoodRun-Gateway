using System.Text.Json.Nodes;

namespace WoodRun.Data.Postgres.Dao;

public sealed record EntityChange(string Operation, string Entity, JsonObject Value, JsonObject? OldValue)
{
    public const string Create = "create";
    public const string Update = "update";
    public const string Delete = "delete";
}
