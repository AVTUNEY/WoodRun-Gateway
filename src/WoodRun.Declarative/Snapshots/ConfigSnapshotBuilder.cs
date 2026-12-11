using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Core.Entities;
using WoodRun.Core.Snapshots;
using WoodRun.Declarative.Loading;
using WoodRun.Declarative.Parsing;
using WoodRun.Schema;
using WoodRun.Schema.Vaults;

namespace WoodRun.Declarative.Snapshots;

public static class ConfigSnapshotBuilder
{
    private const string WorkspacesEntity = "workspaces";
    private const string VaultsEntity = "vaults";

    public static ConfigSnapshot Build(DeclarativeConfiguration configuration, SchemaRegistry entities, VaultSetup? vaults = null, Action<string>? warn = null)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(entities);
        var resolver = VaultResolver.For(vaults ?? VaultSetup.None, configuration.EntitiesOf(VaultsEntity).Values);
        var tables = new SnapshotTables(configuration, entities, resolver, warn);
        return new ConfigSnapshot
        {
            ConfigurationHash = EffectiveHash(configuration),
            DefaultWorkspaceId = configuration.DefaultWorkspaceId ?? "",
            Meta = JsonElement.Parse(configuration.Meta.ToJsonString()),
            Workspaces = tables.Typed<Workspace>(WorkspacesEntity),
            Consumers = tables.Typed<Consumer>("consumers"),
            Certificates = tables.Typed<Certificate>("certificates", CertificateRecord.Prepare),
            Services = tables.Typed<Service>("services"),
            Routes = tables.Typed<Route>("routes"),
            Snis = tables.Typed<Sni>("snis"),
            Upstreams = tables.Typed<Upstream>("upstreams"),
            Targets = tables.Typed<Target>("targets"),
            Plugins = tables.Typed<PluginInstance>("plugins"),
            CaCertificates = tables.Typed<CaCertificate>("ca_certificates"),
            Parameters = tables.Typed<Parameter>("parameters"),
            Vaults = tables.Typed<Vault>("vaults"),
            KeySets = tables.Typed<KeySet>("key_sets"),
            Keys = tables.Typed<Key>("keys"),
            Others = tables.Untyped(),
        };
    }

    private static string EffectiveHash(DeclarativeConfiguration configuration)
    {
        var onlyWorkspaces = configuration.Entities.Keys.All(static name => name == WorkspacesEntity);
        return string.IsNullOrEmpty(configuration.Hash) || onlyWorkspaces ? ConfigurationHash.Empty : configuration.Hash;
    }
}
