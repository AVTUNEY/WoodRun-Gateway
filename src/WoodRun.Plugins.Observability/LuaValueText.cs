using WoodRun.Core.Lua;

namespace WoodRun.Plugins.Observability;

internal static class LuaValueText
{
    private const string Nil = "nil";

    public static string Format(double? value) => value is { } number ? LuaNumberText.Format(number) : Nil;

    public static string Format(string? value) => value ?? Nil;

    public static string Format(int? value) => value is { } number ? LuaNumberText.Format(number) : Nil;
}
