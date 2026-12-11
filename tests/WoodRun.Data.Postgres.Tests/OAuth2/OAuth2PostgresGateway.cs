using System.Net.Http.Json;
using System.Text.Json.Nodes;
using WoodRun.Configuration;
using WoodRun.Data.Postgres.Connection;
using WoodRun.Data.Postgres.Migrations;
using WoodRun.Host.Hosting;

namespace WoodRun.Data.Postgres.Tests.OAuth2;

internal sealed class OAuth2PostgresGateway : IAsyncDisposable
{
    private readonly string _prefix;

    private OAuth2PostgresGateway(string prefix, GatewayHost host)
    {
        _prefix = prefix;
        Host = host;
        Proxy = new HttpClient { BaseAddress = host.ProxyAddresses[0] };
        ProxySsl = new HttpClient(new SocketsHttpHandler { SslOptions = { RemoteCertificateValidationCallback = static (_, certificate, _, _) => certificate is not null } }) { BaseAddress = host.ProxyAddresses[1] };
        Admin = new HttpClient { BaseAddress = host.AdminAddresses[0] };
    }

    public GatewayHost Host { get; }

    public HttpClient Proxy { get; }

    public HttpClient ProxySsl { get; }

    public HttpClient Admin { get; }

    public static async Task<OAuth2PostgresGateway> StartAsync(PostgresServer server)
    {
        var database = await server.CreateDatabaseAsync();
        await using (var connector = await PostgresConnector.ConnectAsync(database, Token))
        {
            await new MigrationRunner(connector, MigrationCatalog.All, TimeProvider.System, static _ => { }).BootstrapAsync(null, Token);
        }

        var prefix = Directory.CreateTempSubdirectory("woodrun-oauth2-postgres-").FullName;
        var loaded = new WoodRunConfigurationLoader().Load(overrides: Settings(prefix, database));
        var configuration = loaded.Configuration ?? throw new InvalidOperationException(loaded.Error);
        var created = await GatewayNodeFactory.CreateAsync(configuration, cancellationToken: Token);
        var node = created.Node ?? throw new InvalidOperationException(created.Error);
        return new OAuth2PostgresGateway(prefix, await GatewayHost.StartAsync(configuration, node, Token));
    }

    public async Task<JsonObject> CreateAsync(string path, JsonObject body)
    {
        using var response = await Admin.PostAsJsonAsync(path, body, Token);
        var text = await response.Content.ReadAsStringAsync(Token);
        Assert.True(response.IsSuccessStatusCode, text);
        return JsonNode.Parse(text)!.AsObject();
    }

    public async Task WaitForRouteAsync(string host)
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/") { Headers = { Host = host } };
            using var response = await Proxy.SendAsync(request, Token);
            if ((int)response.StatusCode != 404)
            {
                return;
            }

            await Task.Delay(100, Token);
        }

        Assert.Fail("route " + host + " never became available");
    }

    public async ValueTask DisposeAsync()
    {
        Proxy.Dispose();
        ProxySsl.Dispose();
        Admin.Dispose();
        await Host.DisposeAsync();
        Directory.Delete(_prefix, recursive: true);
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
        ["proxy_listen"] = "127.0.0.1:0, 127.0.0.1:0 ssl",
        ["admin_listen"] = "127.0.0.1:0",
        ["status_listen"] = "off",
        ["trusted_ips"] = "127.0.0.1",
        ["db_update_frequency"] = 1,
    };

    private static CancellationToken Token => TestContext.Current.CancellationToken;
}
