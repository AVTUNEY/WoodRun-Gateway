using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.Entities.Upstreams;

internal static class UpstreamShorthands
{
    private const string Algorithm = "algorithm";
    private const string HashOn = "hash_on";
    private const string None = "none";
    private const string RoundRobin = "round-robin";
    private const string ConsistentHashing = "consistent-hashing";

    private static readonly string[] _algorithmsWithoutHashing = ["least-connections", "latency"];

    public static IReadOnlyList<ShorthandField> Fields { get; } =
    [
        new ShorthandField { Field = new FieldDefinition { Name = Algorithm, Type = FieldType.String }, Expand = ExpandAlgorithm },
        new ShorthandField { Field = new FieldDefinition { Name = HashOn, Type = FieldType.String }, Expand = ExpandHashOn },
    ];

    private static JsonObject ExpandAlgorithm(JsonNode? value)
    {
        var expanded = new JsonObject { [Algorithm] = value?.DeepClone() };
        if (LuaValues.TryGetString(value, out var algorithm) && _algorithmsWithoutHashing.Contains(algorithm))
        {
            expanded[HashOn] = null;
        }

        return expanded;
    }

    private static JsonObject ExpandHashOn(JsonNode? value)
    {
        if (value is null)
        {
            return new JsonObject { [HashOn] = None };
        }

        var algorithm = LuaValues.TryGetString(value, out var hashOn) && hashOn == None ? RoundRobin : ConsistentHashing;
        return new JsonObject { [HashOn] = value.DeepClone(), [Algorithm] = algorithm };
    }
}
