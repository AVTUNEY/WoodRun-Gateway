using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.Engine;

internal static class ValueMerger
{
    public static JsonObject Merge(EntitySchema schema, JsonObject top, JsonObject? bottom)
    {
        ArgumentNullException.ThrowIfNull(top);
        bottom ??= [];
        var output = JsonTree.CloneObject(bottom);
        foreach (var (key, value) in top)
        {
            output[key] = value?.DeepClone();
        }

        foreach (var field in schema.EachField(bottom))
        {
            var topValue = JsonTree.Get(top, field.Name);
            if (!topValue.IsPresent)
            {
                JsonTree.Put(output, field.Name, JsonTree.Get(bottom, field.Name));
            }
            else if (field.Type == FieldType.Record && !field.Abstract && topValue.Node is JsonObject topRecord)
            {
                var bottomRecord = bottom[field.Name] as JsonObject;
                output[field.Name] = schema.Registry.RecordSchema(field).MergeValues(topRecord, bottomRecord);
            }
        }

        return output;
    }
}
