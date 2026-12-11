using System.Collections.Frozen;

namespace WoodRun.Configuration.Properties;

internal sealed record DynamicKeyNamespace(string Prefix, string? InjectedName, FrozenSet<string> IgnoredDirectives)
{
    public static DynamicKeyNamespace Injected(string injectedName, string prefix, params string[] ignored) =>
        new(prefix, injectedName, ignored.ToFrozenSet(StringComparer.Ordinal));

    public static DynamicKeyNamespace PrefixOnly(string prefix) =>
        new(prefix, null, []);
}
