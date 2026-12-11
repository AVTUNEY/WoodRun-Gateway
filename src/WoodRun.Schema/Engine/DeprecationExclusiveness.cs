using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Errors;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.Engine;

internal static class DeprecationExclusiveness
{
    private const string PathSeparator = ".";

    public static string? Check(JsonObject data, FieldValue value, ShorthandField shorthand)
    {
        var deprecation = shorthand.Field.Deprecation;
        if (value.Node is null || deprecation is null)
        {
            return null;
        }

        if (deprecation.ReplacedWith is { } replacements)
        {
            return replacements
                .Select(replacement => Mismatch(shorthand.Name, value.Node, replacement.Path, Resolve(data, replacement.ReverseMapping, replacement.Path)))
                .FirstOrDefault(static error => error is not null);
        }

        if (shorthand.TranslateBackwards is { } path)
        {
            return Mismatch(shorthand.Name, value.Node, path, Resolve(data, shorthand.TranslateBackwardsWith, path));
        }

        return null;
    }

    public static FieldValue Resolve(JsonObject data, Func<JsonObject, FieldValue>? mapping, IReadOnlyList<string> path)
    {
        var mapped = mapping?.Invoke(data) ?? FieldValue.Absent;
        return IsTruthy(mapped) ? mapped : FieldPath.Walk(data, path);
    }

    private static string? Mismatch(string name, JsonNode value, IReadOnlyList<string> path, FieldValue replacement)
    {
        if (!IsTruthy(replacement) || replacement.Node is null || LuaValues.DeepEquals(replacement.Node, value))
        {
            return null;
        }

        return LuaFormat.Format(
            ValidationMessages.DeprecationMismatch,
            name,
            LuaFormat.NodeText(value),
            string.Join(PathSeparator, path),
            LuaFormat.NodeText(replacement.Node));
    }

    private static bool IsTruthy(FieldValue value) =>
        value.IsPresent && !(LuaValues.IsBoolean(value.Node) && !LuaValues.IsTrue(value.Node));
}
