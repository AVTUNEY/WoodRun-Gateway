using System.Text.Json.Nodes;

namespace WoodRun.Schema.Definitions;

public delegate TransformResult TransformFunction(IReadOnlyList<JsonNode?> arguments);
