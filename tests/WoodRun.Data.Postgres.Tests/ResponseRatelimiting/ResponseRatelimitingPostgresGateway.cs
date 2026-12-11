using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using WoodRun.Configuration;
using WoodRun.Data.Postgres.Connection;
using WoodRun.Data.Postgres.Migrations;
using WoodRun.Host.Hosting;

namespace WoodRun.Data.Postgres.Tests.ResponseRatelimiting;

internal sealed class ResponseRatelimitingPostgresGateway : IAsyncDisposable
{
    private readonly string _prefix;
    private readonly GatewayHost _host;

    private ResponseRatelimitingPostgresGateway(string prefix, GatewayHost host)
    {
        _prefix = prefix;
        _host = host;
        Proxy = new HttpClient { BaseAddress = host.ProxyAddresses[0] };
        Admin = new HttpClient { BaseAddress = host.AdminAddresses[0] };
    }

    public HttpClient Proxy { get; }

    public HttpClient Admin { get; }

    public static async Task<ResponseRatelimitingPostgresGateway> StartAsync(PostgresServer server)
    {
        var database = await server.CreateDatabaseAsync();
        await using (var connector = await PostgresConnector.ConnectAsync(database, Token))
        {
            await new MigrationRunner(connector, MigrationCatalog.All, TimeProvider.System, static _ => { }).BootstrapAsync(null, Token);
        }

        var prefix = Directory.CreateTempSubdirectory("woodrun-response-ratelimiting-postgres-").FullName;
        var loaded = new WoodRunConfigurationLoader().Load(overrides: Settings(prefix, database));
        var configuration = loaded.Configuration ?? throw new InvalidOperationException(loaded.Error);
        var created = await GatewayNodeFactory.CreateAsync(configuration, cancellationToken: Token);
        var node = created.Node ?? throw new InvalidOperationException(created.Error);
        return new ResponseRatelimitingPostgresGateway(prefix, await GatewayHost.StartAsync(configuration, node, Token));
    }

    public async Task<(HttpStatusCode Status, JsonNode? Body)> SendAsync(HttpMethod method, string path, JsonObject? body = null)
    {
        using var request = new HttpRequestMessage(method, path) { Content = body is null ? null : JsonContent.Create(body) };
        using var response = await Admin.SendAsync(request, Token);
        var text = await response.Content.ReadAsStringAsync(Token);
        return (response.StatusCode, text.Length == 0 ? null : JsonNode.Parse(text));
    }

    public async Task<JsonObject> CreateAsync(string path, JsonObject body)
    {
        var (status, created) = await SendAsync(HttpMethod.Post, path, body);
        Assert.Equal(HttpStatusCode.Created, status);
        return created!.AsObject();
    }

    public async ValueTask DisposeAsync()
    {
        Proxy.Dispose();
        Admin.Dispose();
        await _host.DisposeAsync();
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
        ["proxy_listen"] = "127.0.0.1:0",
        ["admin_listen"] = "127.0.0.1:0",
        ["status_listen"] = "off",
        ["db_update_frequency"] = 1,
    };

    private static CancellationToken Token => TestContext.Current.CancellationToken;
}
