using System.Text.Json.Nodes;

namespace WoodRun.Core.Storage;

public sealed record EntityStoragePage(IReadOnlyList<JsonObject> Entities, string? Offset, string? Error);
