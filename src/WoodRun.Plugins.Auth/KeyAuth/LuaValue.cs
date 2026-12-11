namespace WoodRun.Plugins.Auth.KeyAuth;

internal readonly record struct LuaValue(string? Text, bool IsTable, bool IsPresent)
{
    public static LuaValue Nil => default;

    public static LuaValue Table => new(null, true, true);

    public static LuaValue Other => new(null, false, true);

    public bool IsNil => !IsPresent;

    public static LuaValue String(string text) => new(text, false, true);
}
