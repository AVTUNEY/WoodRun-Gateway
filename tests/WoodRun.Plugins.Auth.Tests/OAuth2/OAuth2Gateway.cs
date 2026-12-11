using System.Net.Http.Json;
using System.Text.Json.Nodes;
using WoodRun.Configuration;
using WoodRun.Host.Hosting;

namespace WoodRun.Plugins.Auth.Tests.OAuth2;

internal sealed class OAuth2Gateway : IAsyncDisposable
{
    private const string ProxyListen = "127.0.0.1:0, 127.0.0.1:0 ssl";

    private readonly string _prefix;

    private OAuth2Gateway(string prefix, GatewayHost host)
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

    public static async Task<OAuth2Gateway> StartAsync(string declarativeConfig)
    {
        var prefix = Directory.CreateTempSubdirectory("woodrun-oauth2-tests-").FullName;
        var loaded = new WoodRunConfigurationLoader().Load(overrides: new Dictionary<string, ConfigurationValue>
        {
            ["prefix"] = prefix,
            ["database"] = "off",
            ["proxy_listen"] = ProxyListen,
            ["admin_listen"] = "127.0.0.1:0",
            ["status_listen"] = "off",
            ["trusted_ips"] = "127.0.0.1",
            ["declarative_config_string"] = declarativeConfig,
        });
        var configuration = loaded.Configuration ?? throw new InvalidOperationException(loaded.Error);
        var created = GatewayNodeFactory.Create(configuration);
        var node = created.Node ?? throw new InvalidOperationException(created.Error);
        return new OAuth2Gateway(prefix, await GatewayHost.StartAsync(configuration, node, TestContext.Current.CancellationToken));
    }

    public static Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string path, string? host = null, JsonObject? json = null, IEnumerable<(string Name, string Value)>? headers = null, HttpContent? content = null)
    {
        var request = new HttpRequestMessage(method, path) { Content = json is null ? content : JsonContent.Create(json) };
        if (host is not null)
        {
            request.Headers.Host = host;
        }

        foreach (var (name, value) in headers ?? [])
        {
            request.Headers.TryAddWithoutValidation(name, value);
        }

        return client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public static async Task<JsonObject> JsonAsync(HttpResponseMessage response) =>
        JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!.AsObject();

    public async ValueTask DisposeAsync()
    {
        Proxy.Dispose();
        ProxySsl.Dispose();
        Admin.Dispose();
        await Host.DisposeAsync();
        Directory.Delete(_prefix, recursive: true);
    }
}
