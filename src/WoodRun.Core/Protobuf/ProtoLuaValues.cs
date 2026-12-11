using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Core.Lua;

namespace WoodRun.Core.Protobuf;

internal static class ProtoLuaValues
{
    private const double IntegerLimit = 9223372036854775808.0;
    private const char HashPrefix = '#';
    private const string HexPrefix = "0x";

    public static string TypeName(JsonNode? value) => value switch
    {
        null => "userdata",
        JsonObject or JsonArray => "table",
        JsonValue scalar => scalar.GetValueKind() switch
        {
            JsonValueKind.String => "string",
            JsonValueKind.Number => "number",
            _ => "boolean",
        },
        _ => "nil",
    };

    public static double NumberOf(JsonValue value) => value switch
    {
        _ when value.TryGetValue<double>(out var number) => number,
        _ when value.TryGetValue<long>(out var integer) => integer,
        _ when value.TryGetValue<int>(out var small) => small,
        _ => double.Parse(value.ToJsonString(), CultureInfo.InvariantCulture),
    };

    public static bool IsTruthy(JsonNode? value) => value is not JsonValue scalar || scalar.GetValueKind() != JsonValueKind.False;

    public static bool TryText(JsonNode? value, out string text)
    {
        text = "";
        if (value is not JsonValue scalar || scalar.GetValueKind() != JsonValueKind.String)
        {
            return false;
        }

        text = scalar.GetValue<string>();
        return true;
    }

    public static bool TryBytes(JsonNode? value, out byte[] bytes)
    {
        bytes = [];
        if (!TryText(value, out var text))
        {
            return false;
        }

        bytes = Encoding.Latin1.GetBytes(text);
        return true;
    }

    public static bool TryNumber(JsonNode? value, out double number)
    {
        number = 0;
        if (value is JsonValue scalar && scalar.GetValueKind() == JsonValueKind.Number)
        {
            number = NumberOf(scalar);
            return true;
        }

        return TryText(value, out var text) && LuaNumberParser.TryParse(text, out number);
    }

    public static bool TryInteger(JsonNode? value, out long integer)
    {
        integer = 0;
        if (TryNumber(value, out var number))
        {
            return FromNumber(number, out integer);
        }

        return TryText(value, out var text) && TryPrefixedInteger(text, out integer);
    }

    private static bool FromNumber(double number, out long integer)
    {
        integer = 0;
        if (double.IsNaN(number) || number < -IntegerLimit || number > IntegerLimit)
        {
            return false;
        }

        integer = number >= IntegerLimit ? long.MinValue : (long)number;
        return true;
    }

    private static bool TryPrefixedInteger(string text, out long integer)
    {
        integer = 0;
        var digits = text.AsSpan().TrimStart(' ').TrimStart(HashPrefix);
        var negative = digits.StartsWith("-");
        digits = negative ? digits[1..] : digits;
        var parsed = digits.StartsWith(HexPrefix, StringComparison.OrdinalIgnoreCase)
            ? ulong.TryParse(digits[2..], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var value)
            : ulong.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out value);
        integer = negative ? -(long)value : (long)value;
        return parsed;
    }
}
