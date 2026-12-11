using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace WoodRun.Declarative.Parsing;

internal static partial class YamlScalars
{
    private const int OctalBase = 8;
    private const int BinaryBase = 2;
    private const int SexagesimalBase = 60;

    private static readonly HashSet<string> _nulls = new(["", "~", "null", "Null", "NULL"], StringComparer.Ordinal);

    private static readonly Dictionary<string, bool> _booleans = new(StringComparer.Ordinal)
    {
        ["true"] = true,
        ["True"] = true,
        ["TRUE"] = true,
        ["false"] = false,
        ["False"] = false,
        ["FALSE"] = false,
        ["yes"] = true,
        ["Yes"] = true,
        ["YES"] = true,
        ["no"] = false,
        ["No"] = false,
        ["NO"] = false,
        ["on"] = true,
        ["On"] = true,
        ["ON"] = true,
        ["off"] = false,
        ["Off"] = false,
        ["OFF"] = false,
    };

    private static readonly Dictionary<string, bool> _shortBooleans = new(StringComparer.Ordinal)
    {
        ["y"] = true,
        ["Y"] = true,
        ["n"] = false,
        ["N"] = false,
    };

    public static bool IsNull(string text) => _nulls.Contains(text);

    public static ScalarResult Implicit(string text)
    {
        if (IsNull(text))
        {
            return ScalarResult.Null;
        }

        if (IntegerOrFloat(text) is { } number)
        {
            return ScalarResult.Of(JsonValue.Create(number));
        }

        if (_booleans.TryGetValue(text, out var flag))
        {
            return ScalarResult.Of(JsonValue.Create(flag));
        }

        return (Sexagesimal(text) ?? SexagesimalFloat(text)) is { } sexagesimal
            ? ScalarResult.Of(JsonValue.Create(sexagesimal))
            : ScalarResult.Of(JsonValue.Create(text));
    }

    public static ScalarResult? Explicit(string tag, string text) => tag switch
    {
        "tag:yaml.org,2002:str" => ScalarResult.Of(JsonValue.Create(text)),
        "tag:yaml.org,2002:null" => ScalarResult.Null,
        "tag:yaml.org,2002:bool" => Boolean(text),
        "tag:yaml.org,2002:int" => Number(Octal(text) ?? Decimal(text) ?? Hexadecimal(text) ?? Binary(text) ?? Sexagesimal(text)),
        "tag:yaml.org,2002:float" => Number(Float(text) ?? Octal(text) ?? Decimal(text) ?? Hexadecimal(text) ?? Binary(text) ?? SexagesimalFloat(text)),
        _ => null,
    };

    private static double? IntegerOrFloat(string text) =>
        Octal(text) ?? Decimal(text) ?? Float(text) ?? Hexadecimal(text) ?? Binary(text);

    private static ScalarResult? Boolean(string text) =>
        _booleans.TryGetValue(text, out var flag) || _shortBooleans.TryGetValue(text, out flag)
            ? ScalarResult.Of(JsonValue.Create(flag))
            : null;

    private static ScalarResult? Number(double? value) => value is { } number ? ScalarResult.Of(JsonValue.Create(number)) : null;

    private static double? Octal(string text) =>
        OctalPattern().Match(text) is { Success: true } match ? Signed(match, Digits(match.Groups[2].Value, OctalBase)) : null;

    private static double? Decimal(string text)
    {
        var match = DecimalPattern().Match(text);
        if (!match.Success)
        {
            return null;
        }

        var digits = match.Groups[2].Value.Replace("_", "", StringComparison.Ordinal);
        var accepted = digits == "0" || digits.Length > 1 || digits[0] != '0';
        return accepted ? Signed(match, double.Parse(digits, CultureInfo.InvariantCulture)) : null;
    }

    private static double? Float(string text)
    {
        var cleaned = text.Replace("_", "", StringComparison.Ordinal);
        return text.AsSpan().IndexOfAny(".eE") >= 0 ? LuaNumbers.Parse(cleaned) : null;
    }

    private static double? Hexadecimal(string text) =>
        HexadecimalPattern().Match(text) is { Success: true } match
            ? Signed(match, LuaNumbers.Parse(match.Groups[2].Value.Replace("_", "", StringComparison.Ordinal)) ?? 0)
            : null;

    private static double? Binary(string text) =>
        BinaryPattern().Match(text) is { Success: true } match ? Signed(match, Digits(match.Groups[2].Value, BinaryBase)) : null;

    private static double? Sexagesimal(string text) =>
        SexagesimalPattern().Match(text) is { Success: true } match ? Signed(match, BaseSixty(match.Groups[2].Value)) : null;

    private static double? SexagesimalFloat(string text) =>
        SexagesimalFloatPattern().Match(text) is { Success: true } match
            ? Signed(match, BaseSixty(match.Groups[2].Value) + double.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture))
            : null;

    private static double BaseSixty(string text) =>
        text.Split(':', StringSplitOptions.RemoveEmptyEntries)
            .Aggregate(0d, static (total, part) => (total * SexagesimalBase) + double.Parse(part, CultureInfo.InvariantCulture));

    private static double Digits(string text, int numberBase) =>
        text.Where(static character => character != '_')
            .Aggregate(0d, (total, digit) => (total * numberBase) + (digit - '0'));

    private static double Signed(Match match, double value) => match.Groups[1].Value == "-" ? -value : value;

    [GeneratedRegex(@"\A([+-]?)0_*([0-7][0-7_]*)\z")]
    private static partial Regex OctalPattern();

    [GeneratedRegex(@"\A([+-]?)_*([0-9][0-9_]*)\z")]
    private static partial Regex DecimalPattern();

    [GeneratedRegex(@"\A([+-]?)(0x_*[0-9a-fA-F][0-9a-fA-F_]*)\z")]
    private static partial Regex HexadecimalPattern();

    [GeneratedRegex(@"\A([+-]?)0b_*([01][01_]+)\z")]
    private static partial Regex BinaryPattern();

    [GeneratedRegex(@"\A([+-]?)([0-9]+:[0-5]?[0-9][:0-9]*)\z")]
    private static partial Regex SexagesimalPattern();

    [GeneratedRegex(@"\A([+-]?)([0-9]+:[0-5]?[0-9][:0-9]*)(\.[0-9]+)\z")]
    private static partial Regex SexagesimalFloatPattern();
}
