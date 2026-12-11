namespace WoodRun.Pdk.Plugins;

internal sealed class PluginOrder : IComparer<LoadedPlugin>
{
    public static PluginOrder Instance { get; } = new();

    public int Compare(LoadedPlugin? x, LoadedPlugin? y)
    {
        ArgumentNullException.ThrowIfNull(x);
        ArgumentNullException.ThrowIfNull(y);
        if (x.Priority == y.Priority && x.Priority != 0)
        {
            return string.CompareOrdinal(y.Name, x.Name);
        }

        return y.Priority.CompareTo(x.Priority);
    }
}
