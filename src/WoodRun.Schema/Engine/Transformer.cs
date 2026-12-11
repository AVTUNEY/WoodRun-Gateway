using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Errors;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.Engine;

internal static class Transformer
{
    public static TransformResult Transform(EntitySchema schema, JsonObject input, JsonObject? originalInput, ProcessContext context)
    {
        ArgumentNullException.ThrowIfNull(input);
        var output = input;
        if (schema.Transformations.Count > 0)
        {
            var result = Run(schema, input, originalInput, context);
            if (result.Data is null)
            {
                return result;
            }

            output = result.Data;
        }

        var subschema = schema.GetSubschema(input);
        return subschema is { Transformations.Count: > 0 }
            ? Run(subschema, output, originalInput, context)
            : TransformResult.Ok(output);
    }

    private static TransformResult Run(EntitySchema schema, JsonObject input, JsonObject? originalInput, ProcessContext context)
    {
        JsonObject? output = null;
        foreach (var transformation in schema.Transformations)
        {
            var transform = context == ProcessContext.Select ? transformation.OnRead : transformation.OnWrite;
            if (transform is null)
            {
                continue;
            }

            var arguments = transformation.UsesFieldArguments
                ? Arguments(input, originalInput, output, transformation)
                : [output ?? input];
            if (arguments is null)
            {
                continue;
            }

            var result = transform(arguments);
            if (result.Error is not null)
            {
                return TransformResult.Fail(LuaFormat.Format(ValidationMessages.TransformationError, result.Error));
            }

            output = schema.MergeValues(result.Data ?? [], output ?? input);
        }

        return TransformResult.Ok(output ?? input);
    }

    private static List<JsonNode?>? Arguments(JsonObject input, JsonObject? originalInput, JsonObject? output, Transformation transformation)
    {
        var arguments = new List<JsonNode?>();
        foreach (var name in transformation.Input ?? [])
        {
            var value = FieldPath.Get(output ?? originalInput ?? input, name);
            if (!LuaValues.IsNonEmpty(value))
            {
                return null;
            }

            arguments.Add(originalInput is null ? value.Node : FieldPath.Get(output ?? input, name).Node);
        }

        foreach (var name in transformation.Needs ?? [])
        {
            var value = FieldPath.Get(output ?? input, name);
            if (!LuaValues.IsNonEmpty(value))
            {
                return null;
            }

            arguments.Add(value.Node);
        }

        return arguments;
    }
}
