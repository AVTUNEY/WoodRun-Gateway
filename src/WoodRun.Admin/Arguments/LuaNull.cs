namespace WoodRun.Admin.Arguments;

internal sealed class LuaNull
{
    public static LuaNull Instance { get; } = new();

    private LuaNull()
    {
    }
}
