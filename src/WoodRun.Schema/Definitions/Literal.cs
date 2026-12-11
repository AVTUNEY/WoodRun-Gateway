using System.Text.Json.Nodes;

namespace WoodRun.Schema.Definitions;

public sealed record Literal(JsonNode? Node)
{
    public static Literal Null { get; } = new((JsonNode?)null);

    public bool IsNull => Node is null;

    public static Literal Json(string json) => new(JsonNode.Parse(json));

    public JsonNode? CloneNode() => Node?.DeepClone();

    public static implicit operator Literal(string value) => new(JsonValue.Create(value));

    public static implicit operator Literal(double value) => new(JsonValue.Create(value));

    public static implicit operator Literal(bool value) => new(JsonValue.Create(value));
}
