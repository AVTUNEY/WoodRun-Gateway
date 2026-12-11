using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.Engine;

internal static class AutoFieldProcessor
{
    public static ProcessResult Process(EntitySchema schema, JsonObject data, ProcessContext context, ProcessOptions options)
    {
        ArgumentNullException.ThrowIfNull(data);
        var isSelect = context == ProcessContext.Select;
        if (!isSelect)
        {
            data = JsonTree.CloneObject(data);
        }

        var shorthandErrors = ShorthandExpander.Expand(schema, data, isSelect, options);
        if (shorthandErrors is not null)
        {
            return ProcessResult.Fail(shorthandErrors);
        }

        var result = ProcessFields(schema, data, context, options);
        if (isSelect && result.Data is not null)
        {
            SelectCleanup.Apply(schema, data, options);
        }

        return result;
    }

    private static ProcessResult ProcessFields(EntitySchema schema, JsonObject data, ProcessContext context, ProcessOptions options)
    {
        var isSelect = context == ProcessContext.Select;
        var adjuster = new ContextAdjuster(context, options, schema.Registry);
        var now = schema.Registry.Environment.TimeProvider.GetUtcNow();
        var checkImmutableFields = false;
        foreach (var field in schema.EachField(data).ToList())
        {
            var value = JsonTree.Get(data, field.Name);
            if (!isSelect && field.Auto)
            {
                value = AutoValues.Generate(field, value, context, now);
            }

            var (adjusted, errors) = adjuster.Adjust(field, value);
            if (errors is not null)
            {
                return ProcessResult.Fail(errors);
            }

            checkImmutableFields |= context == ProcessContext.Update && field.Immutable;
            JsonTree.Put(data, field.Name, isSelect ? ForOutput(field, adjusted, options) : adjusted);
        }

        return ProcessResult.Ok(data, checkImmutableFields);
    }

    private static FieldValue ForOutput(FieldDefinition field, FieldValue value, ProcessOptions options)
    {
        if (value.IsNull && !options.Nulls)
        {
            return FieldValue.Absent;
        }

        if (field.Type == FieldType.Integer && LuaValues.TryGetNumber(value.Node, out var number))
        {
            return FieldValue.Of(JsonValue.Create(Math.Floor(number)));
        }

        return value;
    }
}
