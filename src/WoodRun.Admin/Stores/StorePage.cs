using System.Text.Json.Nodes;

namespace WoodRun.Admin.Stores;

internal sealed record StorePage(IReadOnlyList<JsonObject> Rows, string? Offset);
