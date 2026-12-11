using System.Text.Json.Nodes;

namespace WoodRun.Declarative.Flattening;

internal sealed record ExpectedReference(string Workspace, string Field, JsonNode Value, string At);
