using System.Collections.Frozen;
using System.Collections.Immutable;
using WoodRun.Configuration.Defaults;
using WoodRun.Configuration.Properties;

namespace WoodRun.Configuration.Building;

internal static class NginxDirectiveCollector
{
    public static FrozenDictionary<string, ImmutableArray<NginxDirective>> Collect(ConfigurationTable values)
    {
        var claimed = new HashSet<string>(StringComparer.Ordinal);
        var groups = new Dictionary<string, ImmutableArray<NginxDirective>>(StringComparer.Ordinal);
        var keys = values.Keys.Order(StringComparer.Ordinal).ToList();
        foreach (var dynamicNamespace in DynamicKeyNamespaces.All)
        {
            if (dynamicNamespace.InjectedName is { } injectedName)
            {
                groups[injectedName] = CollectNamespace(values, keys, dynamicNamespace, claimed);
            }
        }

        return groups.ToFrozenDictionary(StringComparer.Ordinal);
    }

    private static ImmutableArray<NginxDirective> CollectNamespace(
        ConfigurationTable values,
        List<string> keys,
        DynamicKeyNamespace dynamicNamespace,
        HashSet<string> claimed)
    {
        var directives = new List<NginxDirective>();
        foreach (var key in keys)
        {
            if (claimed.Contains(key) || key.Length <= dynamicNamespace.Prefix.Length || !key.StartsWith(dynamicNamespace.Prefix, StringComparison.Ordinal))
            {
                continue;
            }

            claimed.Add(key);
            var name = key[dynamicNamespace.Prefix.Length..];
            var value = values[key]?.ToDisplayString();
            if (value is not null and not DefaultConfiguration.Unset && !dynamicNamespace.IgnoredDirectives.Contains(name))
            {
                directives.Add(new NginxDirective(name, value));
            }
        }

        return [.. directives.OrderBy(static directive => directive.Name, StringComparer.Ordinal)];
    }
}
