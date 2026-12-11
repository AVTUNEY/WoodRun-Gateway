using System.Text.Json.Nodes;

namespace WoodRun.Declarative.Parsing;

internal sealed record ParsedDocument(JsonNode? Value, bool HasValue, string? Error)
{
    public static ParsedDocument Empty { get; } = new(null, false, null);

    public static ParsedDocument Of(JsonNode? value) => new(value, true, null);

    public static ParsedDocument Fail(string error) => new(null, false, error);
}
