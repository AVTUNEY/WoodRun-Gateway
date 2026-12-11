using System.Collections.Immutable;
using WoodRun.Configuration.Building;
using WoodRun.Configuration.Parsing;
using WoodRun.Configuration.Properties;
using WoodRun.Schema.Vaults;

namespace WoodRun.Configuration.Vaults;

internal static class ConfigurationReferences
{
    private const string VaultSettingPrefix = "vault_";
    private const string InvalidReference = "_INVALID_VAULT_WOODRUN_REFERENCE";

    public static string? Resolve(ConfigurationTable values, ImmutableArray<VaultReference> references, IReadOnlySet<string> loadedVaults, IReadOnlyDictionary<string, string> environment, ReferenceMode mode)
    {
        if (references.IsEmpty)
        {
            return null;
        }

        var backends = new Dictionary<string, IVaultBackend>(StringComparer.Ordinal);
        if (loadedVaults.Contains(EnvVault.VaultName))
        {
            backends[EnvVault.VaultName] = new EnvVault(environment);
        }

        var resolver = VaultResolver.WithoutEntities(new VaultSetup(backends, Settings(values)));
        foreach (var reference in references)
        {
            var (secret, error) = resolver.Resolve(reference.Reference);
            if (secret is null && mode == ReferenceMode.KeepUnresolved)
            {
                continue;
            }

            if (secret is null && mode == ReferenceMode.MarkUnresolved)
            {
                Replace(values, reference, InvalidReference);
                continue;
            }

            if (secret is null)
            {
                var option = reference.Position is { } position ? $"{reference.Property}[{position}]" : reference.Property;
                return $"failed to dereference '{reference.Reference}': {error} for config option '{option}'";
            }

            Replace(values, reference, secret!);
        }

        return null;
    }

    private static void Replace(ConfigurationTable values, VaultReference reference, string secret)
    {
        if (reference.Position is { } position && values[reference.Property] is ListValue list)
        {
            values[reference.Property] = new ListValue(list.Items.SetItem(position - 1, secret));
            return;
        }

        values[reference.Property] = new StringValue(secret);
    }

    private static Dictionary<string, string> Settings(ConfigurationTable values) =>
        values.Keys
            .Where(static key => key.StartsWith(VaultSettingPrefix, StringComparison.Ordinal))
            .Select(key => (key, value: ValueParser.Parse(values[key], PropertyKind.String) as StringValue))
            .Where(static pair => pair.value is not null)
            .ToDictionary(static pair => pair.key, static pair => pair.value!.Value, StringComparer.Ordinal);
}
