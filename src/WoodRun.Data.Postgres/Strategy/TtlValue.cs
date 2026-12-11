using System.Text.Json.Nodes;
using WoodRun.Schema;

namespace WoodRun.Data.Postgres.Strategy;

internal static class TtlValue
{
    private const string CreatedAt = "created_at";
    private const string UpdatedAt = "updated_at";

    public static JsonNode? For(EntitySchema schema, JsonObject attributes, double? ttl, bool isUpdate, TimeProvider time)
    {
        if (ttl is not { } seconds || seconds == 0)
        {
            return null;
        }

        var anchorField = isUpdate ? UpdatedAt : CreatedAt;
        if (ParameterValues.Number(attributes[anchorField]) is { } anchor
            && schema.FieldsByName.TryGetValue(anchorField, out var field) && field.Timestamp && field.Auto)
        {
            return JsonValue.Create(seconds + anchor);
        }

        return JsonValue.Create(seconds + (time.GetUtcNow().ToUnixTimeMilliseconds() / 1000.0));
    }
}
