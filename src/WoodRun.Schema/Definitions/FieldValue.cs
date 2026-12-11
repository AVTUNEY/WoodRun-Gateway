using System.Text.Json.Nodes;

namespace WoodRun.Schema.Definitions;

public readonly record struct FieldValue(bool IsPresent, JsonNode? Node)
{
    public static FieldValue Absent { get; } = new(false, null);

    public static FieldValue Null { get; } = new(true, null);

    public bool IsNull => IsPresent && Node is null;

    public bool IsAbsentOrNull => Node is null;

    public static FieldValue Of(JsonNode? node) => new(true, node);
}
