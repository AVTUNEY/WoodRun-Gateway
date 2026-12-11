using System.Text.Json;
using WoodRun.Core.Entities;

namespace WoodRun.Core.Snapshots;

public sealed class ConfigSnapshot
{
    public const string EmptyConfigurationHash = "00000000000000000000000000000000";

    public static ConfigSnapshot Empty { get; } = new()
    {
        ConfigurationHash = EmptyConfigurationHash,
        DefaultWorkspaceId = "",
        Meta = JsonElement.Parse("{}"),
        Workspaces = new EntityTable<Workspace>("workspaces", "name", []),
        Consumers = new EntityTable<Consumer>("consumers", "username", []),
        Certificates = new EntityTable<Certificate>("certificates", null, []),
        Services = new EntityTable<Service>("services", "name", []),
        Routes = new EntityTable<Route>("routes", "name", []),
        Snis = new EntityTable<Sni>("snis", "name", []),
        Upstreams = new EntityTable<Upstream>("upstreams", "name", []),
        Targets = new EntityTable<Target>("targets", "target", []),
        Plugins = new EntityTable<PluginInstance>("plugins", "instance_name", []),
        CaCertificates = new EntityTable<CaCertificate>("ca_certificates", null, []),
        Parameters = new EntityTable<Parameter>("parameters", null, []),
        Vaults = new EntityTable<Vault>("vaults", "prefix", []),
        KeySets = new EntityTable<KeySet>("key_sets", "name", []),
        Keys = new EntityTable<Key>("keys", "name", []),
        Others = [],
    };

    public required string ConfigurationHash { get; init; }

    public required string DefaultWorkspaceId { get; init; }

    public required JsonElement Meta { get; init; }

    public required EntityTable<Workspace> Workspaces { get; init; }

    public required EntityTable<Consumer> Consumers { get; init; }

    public required EntityTable<Certificate> Certificates { get; init; }

    public required EntityTable<Service> Services { get; init; }

    public required EntityTable<Route> Routes { get; init; }

    public required EntityTable<Sni> Snis { get; init; }

    public required EntityTable<Upstream> Upstreams { get; init; }

    public required EntityTable<Target> Targets { get; init; }

    public required EntityTable<PluginInstance> Plugins { get; init; }

    public required EntityTable<CaCertificate> CaCertificates { get; init; }

    public required EntityTable<Parameter> Parameters { get; init; }

    public required EntityTable<Vault> Vaults { get; init; }

    public required EntityTable<KeySet> KeySets { get; init; }

    public required EntityTable<Key> Keys { get; init; }

    public required IReadOnlyList<EntityTable<UntypedEntity>> Others { get; init; }

    public IReadOnlyList<IEntityTable> Tables =>
    [
        Workspaces, Consumers, Certificates, Services, Routes, Snis, Upstreams, Targets, Plugins,
        CaCertificates, Parameters, Vaults, KeySets, Keys, .. Others,
    ];

    public IEntityTable? FindTable(string name) =>
        Tables.FirstOrDefault(table => string.Equals(table.Name, name, StringComparison.Ordinal));
}
