using System.Collections.Frozen;
using System.Collections.Immutable;
using WoodRun.Configuration.Parsing;

namespace WoodRun.Configuration.Building;

internal static class LoadedNames
{
    private const string Off = "off";
    private const string Bundled = "bundled";

    public static FrozenSet<string> Resolve(ImmutableArray<string> names, ImmutableArray<string> bundled)
    {
        var loaded = new HashSet<string>(StringComparer.Ordinal);
        if (names.IsEmpty || names[0] == Off)
        {
            return loaded.ToFrozenSet(StringComparer.Ordinal);
        }

        foreach (var entry in names)
        {
            var name = LuaWhitespace.Strip(entry);
            if (name == Bundled)
            {
                loaded.UnionWith(bundled);
            }
            else if (name != Off)
            {
                loaded.Add(name);
            }
        }

        return loaded.ToFrozenSet(StringComparer.Ordinal);
    }
}
