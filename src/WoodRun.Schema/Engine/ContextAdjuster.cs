using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Errors;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.Engine;

internal sealed class ContextAdjuster(ProcessContext context, ProcessOptions options, SchemaRegistry registry)
{
    public (FieldValue Value, ErrorTree? Errors) Adjust(FieldDefinition field, FieldValue value)
    {
        if (context == ProcessContext.Select && value.IsNull && field.Required)
        {
            return (MissingFieldDefaults.Resolve(field, value, options, registry), null);
        }

        if (field.Abstract)
        {
            return (value, null);
        }

        if (field.Type == FieldType.Record)
        {
            if (ShouldRecurseRecord(field, value))
            {
                var record = value.IsPresent ? value : MissingFieldDefaults.Resolve(field, value, options, registry);
                if (RecordValues.AsRecord(record.Node) is { } table)
                {
                    var processed = registry.RecordSchema(field).ProcessAutoFields(table, context, options);
                    return processed.Data is null ? (FieldValue.Absent, processed.Errors) : (FieldValue.Of(processed.Data), null);
                }

                value = record;
            }
        }
        else if (LuaValues.IsTable(value.Node))
        {
            value = FieldValue.Of(AdjustCollection(field, value.Node!));
        }

        if (!value.IsPresent && context != ProcessContext.Update)
        {
            return (MissingFieldDefaults.Resolve(field, value, options, registry), null);
        }

        return (value, null);
    }

    private bool ShouldRecurseRecord(FieldDefinition field, FieldValue value) =>
        context == ProcessContext.Update
            ? value.Node is not null
            : !value.IsNull && (value.IsPresent || field.Required);

    private JsonNode AdjustCollection(FieldDefinition field, JsonNode table)
    {
        var (adjusted, subfield) = field.Type switch
        {
            FieldType.Array => (LuaCollections.MakeArray(table), field.Elements),
            FieldType.Set => (LuaCollections.MakeSet(table), field.Elements),
            FieldType.Map => (table, field.Values),
            _ => (table, null),
        };
        if (subfield is not null)
        {
            AdjustChildren(subfield, adjusted);
        }

        return adjusted;
    }

    private void AdjustChildren(FieldDefinition subfield, JsonNode table)
    {
        switch (table)
        {
            case JsonArray array:
                for (var index = 0; index < array.Count; index++)
                {
                    var adjusted = Adjust(subfield, FieldValue.Of(array[index])).Value;
                    if (adjusted.IsPresent && !ReferenceEquals(adjusted.Node, array[index]))
                    {
                        array[index] = JsonTree.Detached(adjusted.Node);
                    }
                }

                break;
            case JsonObject map:
                foreach (var key in map.Select(static property => property.Key).ToList())
                {
                    JsonTree.Put(map, key, Adjust(subfield, FieldValue.Of(map[key])).Value);
                }

                break;
        }
    }
}
