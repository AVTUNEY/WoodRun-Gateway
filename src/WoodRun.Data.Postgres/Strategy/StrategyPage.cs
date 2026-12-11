using System.Text.Json.Nodes;

namespace WoodRun.Data.Postgres.Strategy;

public sealed record StrategyPage(IReadOnlyList<JsonObject> Rows, string? Offset);
