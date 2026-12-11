using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;

namespace WoodRun.Schema.Vaults;

public static class ReferenceResolution
{
    private const string Unresolved = "";

    public static JsonObject Resolve(EntitySchema schema, JsonObject entity, VaultResolver resolver, Action<string>? warn = null)
    {
        ArgumentNullException.ThrowIfNull(schema);
        ArgumentNullException.ThrowIfNull(entity);
        ArgumentNullException.ThrowIfNull(resolver);
        var fields = schema.EachField(entity).ToList();
        if (!HasReferences(fields, entity))
        {
            return entity;
        }

        var copy = entity.DeepClone().AsObject();
        ResolveFields(fields, copy, resolver, warn);
        return copy;
    }

    private static void ResolveFields(IReadOnlyList<FieldDefinition> fields, JsonObject values, VaultResolver resolver, Action<string>? warn)
    {
        foreach (var field in fields)
        {
            var value = values[field.Name];
            switch (field.Type)
            {
                case FieldType.String when field.Referenceable && Reference(value) is { } reference:
                    values[field.Name] = Secret(reference, resolver, warn);
                    break;
                case FieldType.Array or FieldType.Set when field.Elements is { Type: FieldType.String, Referenceable: true } && value is JsonArray array:
                    ResolveItems(array, resolver, warn);
                    break;
                case FieldType.Map when field.Values is { Type: FieldType.String, Referenceable: true } && value is JsonObject map:
                    ResolveEntries(map, resolver, warn);
                    break;
                case FieldType.Record when value is JsonObject record && RecordFields(field) is { } nested:
                    ResolveFields(nested, record, resolver, warn);
                    break;
            }
        }
    }

    private static void ResolveItems(JsonArray array, VaultResolver resolver, Action<string>? warn)
    {
        for (var index = 0; index < array.Count; index++)
        {
            if (Reference(array[index]) is { } reference)
            {
                array[index] = Secret(reference, resolver, warn);
            }
        }
    }

    private static void ResolveEntries(JsonObject map, VaultResolver resolver, Action<string>? warn)
    {
        foreach (var key in map.Select(static entry => entry.Key).ToList())
        {
            if (Reference(map[key]) is { } reference)
            {
                map[key] = Secret(reference, resolver, warn);
            }
        }
    }

    private static JsonValue Secret(string reference, VaultResolver resolver, Action<string>? warn)
    {
        var (value, error) = resolver.Resolve(reference);
        if (value is null)
        {
            warn?.Invoke(error is null ? $"unable to resolve reference {reference}" : $"unable to resolve reference {reference} ({error})");
        }

        return JsonValue.Create(value ?? Unresolved);
    }

    private static bool HasReferences(IEnumerable<FieldDefinition> fields, JsonObject values) => fields.Any(field => field.Type switch
    {
        FieldType.String => field.Referenceable && Reference(values[field.Name]) is not null,
        FieldType.Array or FieldType.Set => field.Elements is { Referenceable: true } && values[field.Name] is JsonArray array && array.Any(static item => Reference(item) is not null),
        FieldType.Map => field.Values is { Referenceable: true } && values[field.Name] is JsonObject map && map.Any(static entry => Reference(entry.Value) is not null),
        FieldType.Record => values[field.Name] is JsonObject record && RecordFields(field) is { } nested && HasReferences(nested, record),
        _ => false,
    });

    private static IReadOnlyList<FieldDefinition>? RecordFields(FieldDefinition field) => field.Fields ?? field.RecordSchema?.Fields;

    private static string? Reference(JsonNode? value) =>
        value is JsonValue text && text.TryGetValue<string>(out var reference) && VaultReferenceParser.IsReference(reference) ? reference : null;
}
