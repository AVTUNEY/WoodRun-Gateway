using System.Text.Json.Nodes;

namespace WoodRun.Schema.Definitions;

public sealed record ReplacedWith(IReadOnlyList<string> Path, Func<JsonObject, FieldValue>? ReverseMapping = null);
