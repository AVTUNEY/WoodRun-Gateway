using System.Text.Json.Nodes;

namespace WoodRun.Declarative.Flattening;

internal sealed record EntityList(string Entity, JsonArray Items, JsonObject? ParentKey, string? ChildKey);
