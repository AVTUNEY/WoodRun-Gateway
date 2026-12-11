using System.Text.Json;
using System.Text.RegularExpressions;

namespace WoodRun.Declarative.Tests.Flatten;

internal static partial class Idempotent
{
    private const string Uuid = "UUID";
    private const string Random = "RANDOM";
    private const long Timestamp = 1234567890;

    private static readonly string[] _sortKeys = ["name", "username", "host", "scope"];
    private static readonly HashSet<string> _timestamps = new(["created_at", "updated_at"], StringComparer.Ordinal);
    private static readonly HashSet<string> _randoms = new(["client_id", "client_secret", "access_token"], StringComparer.Ordinal);

    public static JsonObject Of(OrderedDictionary<string, OrderedDictionary<string, JsonObject>>? entities)
    {
        Assert.NotNull(entities);
        var result = new JsonObject();
        foreach (var (entity, rows) in entities)
        {
            var items = rows.Values.Order(Comparer<JsonObject>.Create(CompareItems)).Select(static item => Normalize(item));
            result[entity] = new JsonArray([.. items]);
        }

        return result;
    }

    public static JsonNode? Normalize(JsonNode? node) => node switch
    {
        JsonObject table => NormalizeObject(table),
        JsonArray array => SortScalars(new JsonArray([.. array.Select(Normalize)])),
        _ => node?.DeepClone(),
    };

    public static void Same(string expectedJson, OrderedDictionary<string, OrderedDictionary<string, JsonObject>>? entities) =>
        DeclarativeTestKit.SameJson(Normalize(JsonNode.Parse(expectedJson))!.ToJsonString(), Of(entities));

    private static JsonObject NormalizeObject(JsonObject table)
    {
        var result = new JsonObject();
        foreach (var (key, value) in table)
        {
            result[key] = key switch
            {
                "id" when value?.GetValueKind() == JsonValueKind.String && UuidPattern().IsMatch(value.GetValue<string>()) => Uuid,
                _ when _timestamps.Contains(key) => Timestamp,
                _ when _randoms.Contains(key) => Random,
                _ => Normalize(value),
            };
        }

        return result;
    }

    private static JsonArray SortScalars(JsonArray array)
    {
        if (array.All(static item => item?.GetValueKind() == JsonValueKind.String))
        {
            return new JsonArray([.. array.Select(static item => item!.GetValue<string>()).Order(StringComparer.Ordinal).Select(static text => (JsonNode)text)]);
        }

        if (array.All(static item => item?.GetValueKind() == JsonValueKind.Number))
        {
            return new JsonArray([.. array.Select(static item => item!.GetValue<double>()).Order().Select(static number => (JsonNode)number)]);
        }

        return array;
    }

    private static int CompareItems(JsonObject? left, JsonObject? right)
    {
        foreach (var key in _sortKeys)
        {
            var leftValue = left?[key]?.GetValueKind() == JsonValueKind.String ? left[key]!.GetValue<string>() : null;
            var rightValue = right?[key]?.GetValueKind() == JsonValueKind.String ? right[key]!.GetValue<string>() : null;
            if (leftValue is not null && rightValue is not null)
            {
                return string.CompareOrdinal(leftValue, rightValue);
            }
        }

        return 0;
    }

    [GeneratedRegex(@"\A[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}\z")]
    private static partial Regex UuidPattern();
}
