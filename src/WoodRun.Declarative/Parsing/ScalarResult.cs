using System.Text.Json.Nodes;

namespace WoodRun.Declarative.Parsing;

internal sealed record ScalarResult(JsonNode? Value)
{
    public static ScalarResult Null { get; } = new((JsonNode?)null);

    public static ScalarResult Of(JsonNode value) => new(value);
}
