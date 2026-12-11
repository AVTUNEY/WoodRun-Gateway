using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;

namespace WoodRun.Schema.Engine;

internal static class MissingFieldDefaults
{
    public static FieldValue Resolve(FieldDefinition field, FieldValue value, ProcessOptions options, SchemaRegistry registry)
    {
        if (field.Default is not null && !options.NoDefaults)
        {
            return FieldValue.Of(DefaultValue(field));
        }

        if (field.Nilable)
        {
            return value;
        }

        if (!field.Required)
        {
            return FieldValue.Null;
        }

        if (field.Abstract)
        {
            return FieldValue.Absent;
        }

        if (field.Type == FieldType.Record)
        {
            var processed = registry.RecordSchema(field).ProcessAutoFields([], ProcessContext.Insert, options);
            return processed.Data is null ? FieldValue.Absent : FieldValue.Of(processed.Data);
        }

        return FieldValue.Absent;
    }

    private static JsonNode? DefaultValue(FieldDefinition field)
    {
        var copy = field.Default!.CloneNode();
        return field.Type is FieldType.Array or FieldType.Set && copy is JsonObject { Count: 0 } ? new JsonArray() : copy;
    }
}
