using System.Text.Json.Nodes;

namespace WoodRun.Schema.Definitions;

public sealed record ShorthandField
{
    public required FieldDefinition Field { get; init; }

    public required Func<JsonNode?, JsonObject?> Expand { get; init; }

    public IReadOnlyList<string>? TranslateBackwards { get; init; }

    public Func<JsonObject, FieldValue>? TranslateBackwardsWith { get; init; }

    public string Name => Field.Name;
}
