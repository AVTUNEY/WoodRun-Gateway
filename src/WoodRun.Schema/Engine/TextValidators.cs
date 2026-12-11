using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Errors;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.Engine;

internal static partial class TextValidators
{
    private const int UuidLength = 36;

    public static ValidatorOutcome Uuid(JsonNode value, FieldDefinition field) =>
        ValidatorOutcome.When(!LuaValues.TryGetString(value, out var text)
            || (text.Length == UuidLength && UuidShape().IsMatch(text)));

    public static ValidatorOutcome IsRegex(JsonNode value, FieldDefinition field) =>
        ValidatorOutcome.When(!LuaValues.TryGetString(value, out var text) || Compiles(text));

    public static ValidatorOutcome LenEq(JsonNode value, FieldDefinition field) =>
        CheckLength(value, field, field.LenEq!.Value, ValidationMessages.LenEq, static (length, limit) => length == limit);

    public static ValidatorOutcome LenMin(JsonNode value, FieldDefinition field) =>
        CheckLength(value, field, EffectiveLenMin(field)!.Value, ValidationMessages.LenMin, static (length, limit) => length >= limit);

    public static ValidatorOutcome LenMax(JsonNode value, FieldDefinition field) =>
        CheckLength(value, field, field.LenMax!.Value, ValidationMessages.LenMax, static (length, limit) => length <= limit);

    public static ValidatorOutcome StartsWith(JsonNode value, FieldDefinition field)
    {
        var expected = field.StartsWith!;
        return ValidatorOutcome.When(
            !LuaValues.TryGetString(value, out var text) || text.StartsWith(expected, StringComparison.Ordinal),
            LuaFormat.Format(ValidationMessages.StartsWith, expected));
    }

    public static int? EffectiveLenMin(FieldDefinition field) =>
        field.LenMin ?? (field.Type == FieldType.String ? 1 : null);

    private static ValidatorOutcome CheckLength(JsonNode value, FieldDefinition field, int limit, string template, Func<int, int, bool> accepts)
    {
        var length = LuaValues.Length(value);
        if (field.Type == FieldType.Map)
        {
            length += LuaValues.CountPairs(value);
        }

        return ValidatorOutcome.When(accepts(length, limit), LuaFormat.Format(template, limit));
    }

    private static bool Compiles(string pattern)
    {
        try
        {
            _ = new Regex(pattern, RegexOptions.None, Regex.InfiniteMatchTimeout);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    [GeneratedRegex("^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex UuidShape();
}
