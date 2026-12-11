using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using WoodRun.Admin;
using WoodRun.Admin.Node;
using WoodRun.Configuration;
using WoodRun.Pdk.Plugins;
using WoodRun.Proxy;
using WoodRun.Proxy.Snapshots;

namespace WoodRun.Host.Hosting;

public sealed class GatewayHost : IAsyncDisposable
{
    private const string SyncLogCategory = "WoodRun.Database";

    private readonly List<WebApplication> _applications;

    private GatewayHost(GatewayNode node, List<WebApplication> applications, IReadOnlyList<Uri> proxy, IReadOnlyList<Uri> admin, IReadOnlyList<Uri> status)
    {
        Node = node;
        _applications = applications;
        ProxyAddresses = proxy;
        AdminAddresses = admin;
        StatusAddresses = status;
    }

    public IReadOnlyList<Uri> ProxyAddresses { get; }

    public IReadOnlyList<Uri> StreamAddresses { get; private init; } = [];

    public IAsyncDisposable? Cluster { get; private init; }

    private IReadOnlyList<IDisposable> PluginResources { get; init; } = [];

    private Pdk.Tracing.Instrumentation.TraceOptions? Tracing { get; init; }

    private UdpListeners? Udp { get; init; }

    private Microsoft.Extensions.Logging.ILoggerFactory? PluginLogging { get; init; }

    public GatewayNode Node { get; }

    public IReadOnlyList<Uri> AdminAddresses { get; }

    public IReadOnlyList<Uri> StatusAddresses { get; }

    public static Task<GatewayHost> StartAsync(WoodRunConfiguration configuration, GatewayNode node, CancellationToken cancellationToken = default) =>
        StartAsync(configuration, node, GatewayPlugins.Bundled, cancellationToken);

    public static async Task<GatewayHost> StartAsync(WoodRunConfiguration configuration, GatewayNode node, GatewayPlugins plugins, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(plugins);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(node);
        var applications = new List<WebApplication>();
        var statistics = new HostStatistics(node);
        var logging = CreatePluginLogging(configuration.Logs.Level);
        var options = ProxyOptionsFactory.Create(configuration, logging.CreateLogger(RequestDebugTokenFile.LogCategory));
        var services = HostPluginServices.Create(configuration, node, options, statistics, logging);
        var definitions = plugins.Runtime(services);
        var snapshots = new ProxySnapshotProvider(node.Snapshots, options.RouterFlavor, DnsSettingsFactory.Create(configuration), plugins: new PluginCatalog(definitions).Only(configuration.LoadedPlugins), services: services);
        statistics.Snapshots = snapshots;
        PluginEndpoints.Register(node, definitions.Where(definition => configuration.LoadedPlugins.Contains(definition.Name)));
        _ = snapshots.Current;
        var proxyCertificates = ProxyTls.Selector(snapshots, DefaultCertificates.Proxy(configuration));
        var adminCertificate = Lazy(() => DefaultCertificates.Admin(configuration));
        var statusCertificate = Lazy(() => DefaultCertificates.Status(configuration));
        var proxy = await StartListenerAsync(applications, node, new(configuration.Listeners.Proxy, ProxyTls.HttpSelector(snapshots, proxyCertificates), BodySizeLimits.Read(configuration, BodySizeLimits.Proxy)), app => app.UseWoodRunProxy(snapshots, options), cancellationToken, static services => services.AddWoodRunProxy());
        var (stream, udp) = await StreamListeners.StartAsync(applications, configuration, new StreamProxyParts(snapshots, options, proxyCertificates), cancellationToken);
        var admin = await StartListenerAsync(applications, node, new(configuration.Listeners.Admin, adminCertificate, BodySizeLimits.Read(configuration, BodySizeLimits.Admin)), app => app.UseWoodRunAdminApi(node), cancellationToken);
        var status = await StartListenerAsync(applications, node, new(configuration.Listeners.Status, statusCertificate), app => app.UseWoodRunStatusApi(node), cancellationToken);
        var health = new UpstreamHealthAdapter(snapshots.HealthViews());
        node.UpstreamHealth = health;
        var logger = applications.Count > 0 ? applications[0].Services.GetRequiredService<Microsoft.Extensions.Logging.ILoggerFactory>().CreateLogger(SyncLogCategory) : Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance;
        Action<string> warn = message => HostLog.DatabaseSyncFailed(logger, message);
        var cluster = await StartClusterAsync(configuration, node, applications, warn, cancellationToken);
        StartDatabaseSync(configuration, node, warn, health, cluster);
        return new GatewayHost(node, applications, proxy, admin, status) { Cluster = cluster, StreamAddresses = stream, Udp = udp, PluginLogging = logging, Tracing = options.Tracing, PluginResources = plugins.OwnsDefinitions ? [.. definitions.OfType<IDisposable>()] : [] };
    }

    private static ILoggerFactory CreatePluginLogging(string level) => Microsoft.Extensions.Logging.LoggerFactory.Create(builder =>
    {
        builder.AddSimpleConsole().SetMinimumLevel(LogLevel.Warning);
        if (level is "debug" or "info" or "notice")
        {
            builder.AddFilter(RequestDebugTokenFile.LogCategory, LogLevel.Information);
        }
    });

    private static void StartDatabaseSync(WoodRunConfiguration configuration, GatewayNode node, Action<string> warn, UpstreamHealthAdapter health, IAsyncDisposable? cluster)
    {
        if (node.Database is { } database)
        {
            database.StartSync(node.Snapshots, DatabaseSyncOptionsFactory.Sync(configuration), node.FirstExpiry, warn, health.Apply, (cluster as WoodRun.Clustering.ControlPlane) is { } controlPlane ? controlPlane.RequestPush : null);
        }
    }

    private static Func<string?, System.Security.Cryptography.X509Certificates.X509Certificate2> Lazy(Func<System.Security.Cryptography.X509Certificates.X509Certificate2> load)
    {
        var certificate = new Lazy<System.Security.Cryptography.X509Certificates.X509Certificate2>(load);
        return _ => certificate.Value;
    }

    public Task WaitForShutdownAsync(CancellationToken cancellationToken = default) =>
        Task.WhenAll(_applications.Select(application => application.WaitForShutdownAsync(cancellationToken)));

    public async ValueTask DisposeAsync()
    {
        if (Udp is not null)
        {
            await Udp.DisposeAsync();
        }

        if (Cluster is not null)
        {
            await Cluster.DisposeAsync();
        }

        foreach (var application in _applications)
        {
            await application.StopAsync();
            await application.DisposeAsync();
        }

        if (Node.Database is { } database)
        {
            await database.DisposeAsync();
        }

        PluginLogging?.Dispose();
        Tracing?.Dispose();
        foreach (var resource in PluginResources)
        {
            resource.Dispose();
        }
    }

    private static async Task<IAsyncDisposable?> StartClusterAsync(WoodRunConfiguration configuration, GatewayNode node, List<WebApplication> applications, Action<string> warn, CancellationToken cancellationToken) =>
        configuration.Cluster.Role switch
        {
            ClusterRole.ControlPlaneRole => await ClusterRole.StartControlPlaneAsync(configuration, node, applications, warn, cancellationToken),
            ClusterRole.DataPlaneRole => ClusterRole.StartDataPlane(configuration, node, warn),
            _ => null,
        };

    private static async Task<IReadOnlyList<Uri>> StartListenerAsync(
        List<WebApplication> applications,
        GatewayNode node,
        ListenerGroup group,
        Action<WebApplication> configure,
        CancellationToken cancellationToken,
        Action<IServiceCollection>? services = null)
    {
        var bindable = group.Listeners.Where(ListenerBinding.CanBind).ToList();
        if (bindable.Count == 0)
        {
            return [];
        }

        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.Logging.AddSimpleConsole();
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        builder.Logging.AddFilter(ProxyPipeline.LogCategory, LogLevel.Information);
        services?.Invoke(builder.Services);
        builder.WebHost.ConfigureKestrel(options =>
        {
            options.AddServerHeader = false;
            options.Limits.MaxRequestBodySize = group.MaxRequestBodySize;
            bindable.ForEach(listener => ListenerBinding.Bind(options, listener, node, group.Certificates));
        });
        var application = builder.Build();
        configure(application);
        await application.StartAsync(cancellationToken);
        applications.Add(application);
        var addresses = application.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()?.Addresses ?? [];
        return [.. addresses.Select(static address => new Uri(address))];
    }
}
