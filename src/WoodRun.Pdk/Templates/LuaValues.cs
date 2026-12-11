using WoodRun.Core.Lua;

namespace WoodRun.Pdk.Templates;

internal static class LuaValues
{
    public static bool IsTruthy(object? value) => value is not (null or false);

    public static string TypeName(object? value) => value switch
    {
        null => "nil",
        string => "string",
        double => "number",
        bool => "boolean",
        LuaTable => "table",
        _ => "function",
    };

    public static string ToText(object? value) => value switch
    {
        null => "nil",
        string text => text,
        double number => LuaNumberText.Format(number),
        bool flag => flag ? "true" : "false",
        LuaTable => "table",
        _ => "function",
    };

    public static bool AreEqual(object? left, object? right) => (left, right) switch
    {
        (null, null) => true,
        (string a, string b) => a == b,
        (double a, double b) => a == b,
        (bool a, bool b) => a == b,
        _ => ReferenceEquals(left, right),
    };
}
