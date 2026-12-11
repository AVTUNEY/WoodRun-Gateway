using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;

namespace WoodRun.Core.Entities;

public static class EntityJson
{
    private const double MaxExactInteger = 9007199254740992;

    public static T ToEntity<T>(JsonObject validated)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(validated);
        var normalized = NormalizeNumbers(validated);
        return normalized.Deserialize(TypeInfo<T>())
            ?? throw new InvalidOperationException($"{typeof(T).Name} cannot be read from null.");
    }

    public static JsonObject ToJson<T>(T entity)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(entity);
        return JsonSerializer.SerializeToNode(entity, TypeInfo<T>())!.AsObject();
    }

    private static JsonTypeInfo<T> TypeInfo<T>() =>
        EntityJsonContext.Default.GetTypeInfo(typeof(T)) as JsonTypeInfo<T>
            ?? throw new InvalidOperationException($"{typeof(T).Name} is not an entity record.");

    private static JsonNode? NormalizeNumbers(JsonNode? node) => node switch
    {
        JsonObject table => new JsonObject(table.Select(static property => KeyValuePair.Create(property.Key, NormalizeNumbers(property.Value)))),
        JsonArray array => new JsonArray([.. array.Select(NormalizeNumbers)]),
        JsonValue value when value.GetValueKind() == JsonValueKind.Number => AsInteger(value),
        _ => node?.DeepClone(),
    };

    private static JsonValue AsInteger(JsonValue value)
    {
        var number = value.GetValue<double>();
        return double.IsFinite(number) && number == Math.Floor(number) && Math.Abs(number) <= MaxExactInteger
            ? JsonValue.Create((long)number)
            : JsonValue.Create(number);
    }
}
