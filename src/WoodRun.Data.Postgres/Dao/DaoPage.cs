using System.Text.Json.Nodes;

namespace WoodRun.Data.Postgres.Dao;

public sealed record DaoPage(IReadOnlyList<JsonObject> Entities, string? Offset);
