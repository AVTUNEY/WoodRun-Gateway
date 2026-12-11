using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Errors;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.Engine;

internal static class TransformationChecks
{
    public static void Run(EntitySchema schema, JsonObject input, JsonObject? originalInput, JsonObject? readBeforeWriteEntity, ErrorTree errors)
    {
        foreach (var transformation in schema.Transformations.Where(static transformation => transformation.UsesFieldArguments))
        {
            Check(transformation, input, originalInput, readBeforeWriteEntity, errors);
        }

        var subschema = schema.GetSubschema(input);
        if (subschema is not null)
        {
            Run(subschema, input, originalInput, readBeforeWriteEntity, errors);
        }
    }

    private static void Check(Transformation transformation, JsonObject input, JsonObject? originalInput, JsonObject? readBeforeWriteEntity, ErrorTree errors)
    {
        var source = originalInput ?? input;
        var inputs = transformation.Input ?? [];
        var needs = transformation.Needs ?? [];
        var noneSet = !inputs.Any(name => LuaValues.IsNonEmpty(FieldPath.Get(source, name)));
        var needsChanged = readBeforeWriteEntity is not null
            && needs.Any(name => !SameValue(FieldPath.Get(source, name), FieldPath.Get(readBeforeWriteEntity, name)));
        if (!needsChanged && noneSet)
        {
            return;
        }

        var error = FieldGroups.MutuallyRequired(needsChanged ? source : input, [.. inputs, .. needs])
            ?? FieldGroups.MutuallyRequired(source, inputs);
        if (error is not null)
        {
            errors.AddEntityError(LuaFormat.Format(ValidationMessages.MutuallyRequired, error));
        }
    }

    private static bool SameValue(FieldValue left, FieldValue right) =>
        left.IsPresent == right.IsPresent && LuaValues.RawEquals(left.Node, right.Node);
}
