using System.Net.Http.Json;
using WoodRun.Configuration;
using WoodRun.Data.Postgres.Connection;
using WoodRun.Data.Postgres.Migrations;
using WoodRun.Host.Hosting;
using WoodRun.Pdk.Plugins;
using WoodRun.Plugins.Traffic.Acme;

namespace WoodRun.Data.Postgres.Tests.Acme;

internal sealed class AcmePostgresGateway : IAsyncDisposable
{
    private readonly string _prefix;

    private AcmePostgresGateway(string prefix, GatewayHost host, AcmeDefinition definition)
    {
        _prefix = prefix;
        Host = host;
        Definition = definition;
        Proxy = new HttpClient { BaseAddress = host.ProxyAddresses[0] };
        Admin = new HttpClient { BaseAddress = host.AdminAddresses[0] };
    }

    public GatewayHost Host { get; }

    public AcmeDefinition Definition { get; }

    public HttpClient Proxy { get; }

    public HttpClient Admin { get; }

    public WoodRun.Core.Storage.IEntityStorage Storage => Definition.Runtime.Services.Storage!;

    public static async Task<AcmePostgresGateway> StartAsync(PostgresServer server)
    {
        var database = await server.CreateDatabaseAsync();
        await using (var connector = await PostgresConnector.ConnectAsync(database, Token))
        {
            await new MigrationRunner(connector, MigrationCatalog.All, TimeProvider.System, static _ => { }).BootstrapAsync(null, Token);
        }

        var prefix = Directory.CreateTempSubdirectory("woodrun-acme-postgres-").FullName;
        var loaded = new WoodRunConfigurationLoader().Load(overrides: Settings(prefix, database));
        var configuration = loaded.Configuration ?? throw new InvalidOperationException(loaded.Error);
        AcmeDefinition? definition = null;
        var plugins = new GatewayPlugins(services => Plugins(services, created => definition = created));
        var created = await GatewayNodeFactory.CreateAsync(configuration, plugins, Token);
        var node = created.Node ?? throw new InvalidOperationException(created.Error);
        var host = await GatewayHost.StartAsync(configuration, node, plugins, Token);
        return new AcmePostgresGateway(prefix, host, definition ?? throw new InvalidOperationException("the acme plugin was not created"));
    }

    public async Task<HttpResponseMessage> GetAsync(string path, string host)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Host = host;
        return await Proxy.SendAsync(request, Token);
    }

    public Task<HttpResponseMessage> PostAsync(string path, object body) => Admin.PostAsJsonAsync(path, body, Token);

    public static async Task WaitUntilAsync(Func<Task<bool>> condition)
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            if (await condition())
            {
                return;
            }

            await Task.Delay(100, Token);
        }

        Assert.Fail("condition never became true");
    }

    public async ValueTask DisposeAsync()
    {
        Proxy.Dispose();
        Admin.Dispose();
        await Host.DisposeAsync();
        Directory.Delete(_prefix, recursive: true);
    }

    private static IReadOnlyList<IPluginDefinition> Plugins(PluginServices services, Action<AcmeDefinition> capture)
    {
        var all = BundledPlugins.Create(services);
        if (!ReferenceEquals(services, PluginServices.Default))
        {
            capture(all.OfType<AcmeDefinition>().Single());
        }

        return all;
    }

    private static Dictionary<string, ConfigurationValue> Settings(string prefix, PostgresOptions database) => new()
    {
        ["prefix"] = prefix,
        ["database"] = "postgres",
        ["pg_host"] = database.Host,
        ["pg_port"] = database.Port,
        ["pg_user"] = database.User,
        ["pg_password"] = database.Password ?? "",
        ["pg_database"] = database.Database,
        ["proxy_listen"] = "127.0.0.1:0",
        ["admin_listen"] = "127.0.0.1:0",
        ["status_listen"] = "off",
        ["db_update_frequency"] = 1,
    };

    private static CancellationToken Token => TestContext.Current.CancellationToken;
}
