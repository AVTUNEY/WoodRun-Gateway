using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Server.Kestrel.Https;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WoodRun.Admin.Node;
using WoodRun.Clustering;
using WoodRun.Configuration;
using WoodRun.Core;
using WoodRun.Data.Postgres.Export;
using WoodRun.Declarative.Snapshots;

namespace WoodRun.Host.Hosting;

internal static class ClusterRole
{
    public const string ControlPlaneRole = "control_plane";
    public const string DataPlaneRole = "data_plane";

    private const double DefaultPurgeDelay = 1209600;

    public static IReadOnlyDictionary<string, string> Plugins(GatewayNode node) =>
        node.Info.AvailablePlugins.Keys.ToDictionary(static name => name, static _ => ProductVersion.Current, StringComparer.Ordinal);

    public static async Task<ControlPlane> StartControlPlaneAsync(WoodRunConfiguration configuration, GatewayNode node, List<WebApplication> applications, Action<string> warn, CancellationToken cancellationToken)
    {
        var database = node.Database ?? throw new InvalidOperationException("a control plane needs a database");
        var export = new DatabaseExport(database.Daos, GatewayNode.DatabaseEntities(node.Loader));
        var registry = new PostgresDataPlaneRegistry(database.Connector, configuration.Cluster.DataPlanePurgeDelay ?? DefaultPurgeDelay);
        var options = new ControlPlaneOptions
        {
            Version = ProductVersion.Current,
            Plugins = Plugins(node),
            PushDelay = TimeSpan.FromSeconds(configuration.Database.UpdateFrequency ?? 5),
            MaxPayload = (int)(configuration.Cluster.MaxPayload ?? 16777216),
        };
        var controlPlane = new ControlPlane(options, async token => (await export.ExportAsync(token)).Config, registry, TimeProvider.System, warn);
        controlPlane.Start();
        controlPlane.RequestPush();
        await StartListenerAsync(configuration, applications, controlPlane, ClusterTlsFactory.Create(configuration), cancellationToken);
        return controlPlane;
    }

    public static DataPlane StartDataPlane(WoodRunConfiguration configuration, GatewayNode node, Action<string> warn)
    {
        var options = new DataPlaneOptions
        {
            ControlPlane = configuration.Cluster.ControlPlane ?? "127.0.0.1:8005",
            NodeId = node.Info.NodeId,
            Hostname = node.Info.Hostname,
            Version = ProductVersion.Current,
            Plugins = Plugins(node),
            Labels = DataPlaneLabels.Parse(configuration.Cluster.DataPlaneLabels),
            Tls = ClusterTlsFactory.Create(configuration),
            MaxPayload = (int)(configuration.Cluster.MaxPayload ?? 16777216),
        };
        var dataPlane = new DataPlane(options, (update, token) => ApplyAsync(configuration, node, update, token), () => node.Snapshots.Current.ConfigurationHash, TimeProvider.System, warn);
        dataPlane.Start();
        return dataPlane;
    }

    public static string? Apply(GatewayNode node, ConfigUpdate update)
    {
        var parsed = node.Loader.ParseTable((System.Text.Json.Nodes.JsonObject)update.Config.DeepClone(), update.Hash);
        if (parsed.Configuration is not { } configuration)
        {
            return parsed.ErrorText;
        }

        node.Snapshots.Swap(ConfigSnapshotBuilder.Build(configuration, node.Loader.Entities, node.Vaults));
        return null;
    }

    private static async Task<string?> ApplyAsync(WoodRunConfiguration configuration, GatewayNode node, ConfigUpdate update, CancellationToken cancellationToken)
    {
        if (Apply(node, update) is { } error)
        {
            return error;
        }

        await ConfigCache.SaveAsync(configuration.Prefix, update, cancellationToken);
        return null;
    }

    private static async Task StartListenerAsync(WoodRunConfiguration configuration, List<WebApplication> applications, ControlPlane controlPlane, ClusterTls tls, CancellationToken cancellationToken)
    {
        var listeners = configuration.Listeners.Cluster.Where(ListenerBinding.CanBind).ToList();
        if (listeners.Count == 0)
        {
            return;
        }

        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(options =>
        {
            options.AddServerHeader = false;
            foreach (var listener in listeners)
            {
                ListenerBinding.BindCluster(options, listener, https => Secure(https, tls));
            }
        });
        var application = builder.Build();
        application.UseWebSockets();
        application.Map(ClusterProtocol.Path, controlPlane.HandleAsync);
        await application.StartAsync(cancellationToken);
        applications.Add(application);
    }

    private static void Secure(HttpsConnectionAdapterOptions https, ClusterTls tls)
    {
        https.ServerCertificate = tls.Certificate;
        https.ClientCertificateMode = ClientCertificateMode.RequireCertificate;
        https.ClientCertificateValidation = (certificate, _, _) => tls.AcceptsDataPlane(certificate);
    }
}
