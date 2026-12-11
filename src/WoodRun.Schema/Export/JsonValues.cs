using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;

namespace WoodRun.Schema.Export;

internal static class JsonValues
{
    private const string NotANumber = "nan";
    private const string Infinity = "inf";
    private const string NegativeInfinity = "-inf";

    public static JsonNode? Literal(Literal literal, bool isArray) => Jsonable(literal.CloneNode(), isArray);

    public static JsonArray Literals(IEnumerable<Literal> literals) => [.. literals.Select(static literal => Jsonable(literal.CloneNode(), false))];

    public static JsonArray Strings(IEnumerable<string> values) => [.. values.Select(static value => (JsonNode?)JsonValue.Create(value))];

    public static JsonNode Number(double value) => value switch
    {
        double.NaN => JsonValue.Create(NotANumber),
        double.PositiveInfinity => JsonValue.Create(Infinity),
        double.NegativeInfinity => JsonValue.Create(NegativeInfinity),
        _ when Math.Floor(value) == value && Math.Abs(value) < long.MaxValue => JsonValue.Create((long)value),
        _ => JsonValue.Create(value),
    };

    private static JsonNode? Jsonable(JsonNode? node, bool isArray) => node switch
    {
        JsonObject { Count: 0 } => new JsonArray(),
        JsonObject json when !isArray => new JsonObject(json.Select(static entry => KeyValuePair.Create(entry.Key, Jsonable(entry.Value?.DeepClone(), false)))),
        JsonArray array => new JsonArray([.. array.Select(static item => Jsonable(item?.DeepClone(), false))]),
        JsonValue value when value.GetValueKind() == JsonValueKind.Number => Number(double.Parse(value.ToJsonString(), System.Globalization.CultureInfo.InvariantCulture)),
        _ => node,
    };
}
