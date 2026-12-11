using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;

namespace WoodRun.Schema.Lua;

internal static class LuaFormat
{
    private const string NumberFormat = "G14";
    private const string NilText = "nil";
    private const string TableText = "table";
    private const string NullText = "userdata: NULL";
    private const string ListSeparator = ", ";

    public static string Format(string template, params object?[] arguments)
    {
        var output = new StringBuilder();
        var next = 0;
        for (var position = 0; position < template.Length; position++)
        {
            var character = template[position];
            if (character != '%' || position + 1 >= template.Length)
            {
                output.Append(character);
                continue;
            }

            var directive = template[++position];
            output.Append(directive switch
            {
                's' => ToText(next < arguments.Length ? arguments[next++] : null),
                'd' => ToInteger(next < arguments.Length ? arguments[next++] : null),
                _ => directive.ToString(),
            });
        }

        return output.ToString();
    }

    public static string Number(double value)
    {
        if (double.IsNaN(value))
        {
            return "nan";
        }

        if (double.IsInfinity(value))
        {
            return value > 0 ? "inf" : "-inf";
        }

        if (value == 0)
        {
            return double.IsNegative(value) ? "-0" : "0";
        }

        return value.ToString(NumberFormat, CultureInfo.InvariantCulture).Replace('E', 'e');
    }

    public static string ToText(object? value) => value switch
    {
        null => NilText,
        string text => text,
        double number => Number(number),
        int number => Number(number),
        bool flag => flag ? "true" : "false",
        JsonNode node => NodeText(node),
        _ => value.ToString() ?? NilText,
    };

    public static string NodeText(JsonNode? node)
    {
        if (node is null)
        {
            return NullText;
        }

        if (node is JsonObject or JsonArray)
        {
            return TableText;
        }

        if (LuaValues.TryGetNumber(node, out var number))
        {
            return Number(number);
        }

        return LuaValues.TryGetString(node, out var text) ? text : ToText(LuaValues.IsTrue(node));
    }

    public static string QuotedList(IEnumerable<string> words) =>
        string.Join(ListSeparator, words.Select(static word => "'" + word + "'"));

    public static string QuotedGroups(IEnumerable<IEnumerable<string>> groups) =>
        string.Join(ListSeparator, groups.Select(static group => "(" + QuotedList(group) + ")"));

    public static string Concat(IEnumerable<object?> values) =>
        string.Join(ListSeparator, values.Select(ToText));

    private static string ToInteger(object? value) => value switch
    {
        double number => Math.Truncate(number).ToString("F0", CultureInfo.InvariantCulture),
        int number => number.ToString(CultureInfo.InvariantCulture),
        _ => ToText(value),
    };
}
