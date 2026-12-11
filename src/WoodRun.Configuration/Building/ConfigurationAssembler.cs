using System.Collections.Frozen;
using System.Collections.Immutable;
using WoodRun.Configuration.Files;
using WoodRun.Configuration.Listeners;
using WoodRun.Configuration.Merging;
using WoodRun.Configuration.Properties;

namespace WoodRun.Configuration.Building;

internal sealed class ConfigurationAssembler(ConfigurationTable values, IConfigurationFileSystem fileSystem)
{
    public ConfigurationLoadResult Assemble(MergeResult merge, IEnumerable<string> validationWarnings, ImmutableArray<VaultReference> references, FrozenSet<string> loadedVaults)
    {
        RemoveUnknownProperties(merge.KnownProperties);
        var prefix = AbsolutePaths.ResolvePrefix(values, fileSystem);
        AbsolutePaths.ResolveTrustedCertificates(values, fileSystem, prefix);
        PrefixPaths.Attach(values, prefix);
        var directives = NginxDirectiveCollector.Collect(values);
        var listeners = ListenerSetBuilder.Build(values, out var listenerError);
        if (listeners is null)
        {
            return ConfigurationLoadResult.Failure(listenerError ?? string.Empty);
        }

        AbsolutePaths.ResolveCertificates(values, fileSystem);
        if (DerivedValues.AttachAdminGuiOrigins(values) is { } originError)
        {
            return ConfigurationLoadResult.Failure(originError);
        }

        DerivedValues.AttachClusterTunnel(values);
        var warnings = merge.Warnings.Concat(validationWarnings).ToList();
        if (DerivedValues.DisableRpcSyncWithoutRpc(values) is { } rpcWarning)
        {
            warnings.Add(rpcWarning);
        }

        return ConfigurationLoadResult.Success(Create(prefix, listeners, directives, references, loadedVaults, [.. warnings]));
    }

    private void RemoveUnknownProperties(FrozenSet<string> knownProperties)
    {
        foreach (var property in values.Keys.Where(property => !knownProperties.Contains(property)).ToList())
        {
            values[property] = null;
        }
    }

    private WoodRunConfiguration Create(
        string prefix,
        ListenerSettings listeners,
        FrozenDictionary<string, ImmutableArray<NginxDirective>> directives,
        ImmutableArray<VaultReference> references,
        FrozenSet<string> loadedVaults,
        ImmutableArray<string> warnings)
    {
        return new()
        {
            Prefix = prefix,
            Logs = LogSettings.From(values),
            Listeners = listeners,
            Tls = TlsSettings.From(values),
            Proxy = ProxySettings.From(values),
            Database = DatabaseSettings.From(values),
            Dns = DnsSettings.From(values),
            Cluster = ClusterSettings.From(values),
            AdminGui = AdminGuiSettings.From(values),
            Runtime = RuntimeSettings.From(values),
            Plugins = values.GetList("plugins"),
            LoadedPlugins = LoadedNames.Resolve(values.GetList("plugins"), KnownNames.BundledPlugins),
            Vaults = values.GetList("vaults"),
            LoadedVaults = loadedVaults,
            VaultReferences = references,
            NginxDirectives = directives,
            Values = values.Values.ToFrozenDictionary(StringComparer.Ordinal),
            Warnings = warnings,
        };
    }
}
