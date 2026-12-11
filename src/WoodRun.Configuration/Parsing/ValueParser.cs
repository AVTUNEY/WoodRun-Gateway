using System.Collections.Immutable;
using WoodRun.Configuration.Properties;

namespace WoodRun.Configuration.Parsing;

internal static class ValueParser
{
    private const string On = "on";
    private const string Off = "off";
    private const string TrueText = "true";
    private const char ListSeparator = ',';

    public static ConfigurationValue? Parse(ConfigurationValue? value, PropertyKind kind)
    {
        if (value is StringValue text)
        {
            value = new StringValue(LuaWhitespace.Strip(text.Value));
        }

        var parsed = kind switch
        {
            PropertyKind.Boolean => new BooleanValue(IsTruthySwitch(value)),
            PropertyKind.NginxBoolean => new StringValue(IsOnSwitch(value) ? On : Off),
            PropertyKind.String => value is null ? null : new StringValue(value.ToDisplayString()),
            PropertyKind.Number => ToNumber(value),
            PropertyKind.Array when value is StringValue list => SplitList(list.Value),
            _ => value,
        };

        return parsed is StringValue { Value.Length: 0 } ? null : parsed;
    }

    public static ListValue SplitList(string value)
    {
        var items = ImmutableArray.CreateBuilder<string>();
        foreach (var part in value.Split(ListSeparator))
        {
            var item = LuaWhitespace.Strip(part);
            if (item.Length > 0)
            {
                items.Add(item);
            }
        }

        return new ListValue(items.ToImmutable());
    }

    public static string SwitchText(bool value) => value ? On : Off;

    private static bool IsTruthySwitch(ConfigurationValue? value) =>
        value is BooleanValue { Value: true } or StringValue { Value: On or TrueText };

    private static bool IsOnSwitch(ConfigurationValue? value) =>
        value is BooleanValue { Value: true } or StringValue { Value: On };

    private static NumberValue? ToNumber(ConfigurationValue? value) => value switch
    {
        NumberValue number => number,
        StringValue text when LuaNumber.TryParse(text.Value, out var parsed) => new NumberValue(parsed),
        _ => null,
    };
}
