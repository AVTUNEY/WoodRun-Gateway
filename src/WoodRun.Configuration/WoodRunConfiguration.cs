using System.Collections.Frozen;
using System.Collections.Immutable;
using WoodRun.Configuration.Properties;

namespace WoodRun.Configuration;

public sealed record WoodRunConfiguration
{
    public required string Prefix { get; init; }

    public required LogSettings Logs { get; init; }

    public required ListenerSettings Listeners { get; init; }

    public required TlsSettings Tls { get; init; }

    public required ProxySettings Proxy { get; init; }

    public required DatabaseSettings Database { get; init; }

    public required DnsSettings Dns { get; init; }

    public required ClusterSettings Cluster { get; init; }

    public required AdminGuiSettings AdminGui { get; init; }

    public required RuntimeSettings Runtime { get; init; }

    public required ImmutableArray<string> Plugins { get; init; }

    public required IReadOnlySet<string> LoadedPlugins { get; init; }

    public required ImmutableArray<string> Vaults { get; init; }

    public required IReadOnlySet<string> LoadedVaults { get; init; }

    public required ImmutableArray<VaultReference> VaultReferences { get; init; }

    public required FrozenDictionary<string, ImmutableArray<NginxDirective>> NginxDirectives { get; init; }

    public required FrozenDictionary<string, ConfigurationValue> Values { get; init; }

    public required ImmutableArray<string> Warnings { get; init; }

    public FrozenDictionary<string, ConfigurationValue> ToRedactedValues()
    {
        var redacted = new Dictionary<string, ConfigurationValue>(Values, StringComparer.Ordinal);
        foreach (var reference in VaultReferences.Where(static reference => !KnownNames.SensitiveProperties.Contains(reference.Property)))
        {
            redacted[reference.Property] = WithReference(redacted.GetValueOrDefault(reference.Property), reference);
        }

        foreach (var property in KnownNames.SensitiveProperties.Where(redacted.ContainsKey))
        {
            redacted[property] = new StringValue(KnownNames.SensitivePlaceholder);
        }

        return redacted.ToFrozenDictionary(StringComparer.Ordinal);
    }

    private static ConfigurationValue WithReference(ConfigurationValue? current, VaultReference reference)
    {
        if (reference.Position is not { } position || current is not ListValue list || position > list.Items.Length)
        {
            return new StringValue(reference.Reference);
        }

        return new ListValue(list.Items.SetItem(position - 1, reference.Reference));
    }
}
