namespace WoodRun.Pdk.Templates;

internal sealed class LuaTable(Func<object, object?> lookup)
{
    public object? Index(object key) => lookup(key);

    public static LuaTable Of(IReadOnlyList<object?> values) =>
        new(key => key is double index && index >= 1 && index <= values.Count && index == Math.Floor(index) ? values[(int)index - 1] : null);

    public static LuaTable Of(IReadOnlyDictionary<string, object?> values) =>
        new(key => key is string name ? values.GetValueOrDefault(name) : null);
}
