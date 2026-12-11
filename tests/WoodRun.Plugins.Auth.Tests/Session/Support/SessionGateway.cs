using System.Text.Json.Nodes;
using WoodRun.Configuration;
using WoodRun.Host.Hosting;
using WoodRun.Pdk.Plugins;
using WoodRun.Plugins.Auth.Session;

namespace WoodRun.Plugins.Auth.Tests.Session.Support;

internal sealed class SessionGateway : IAsyncDisposable
{
    private const string LoadedPlugins = "bundled,ctx-checker";
    private const string SessionPluginName = "session";

    private readonly string _prefix;
    private readonly SessionUpstream _upstream;

    private SessionGateway(string prefix, SessionUpstream upstream, GatewayHost host)
    {
        _prefix = prefix;
        _upstream = upstream;
        Host = host;
        Proxy = new HttpClient(new SocketsHttpHandler { UseCookies = false }) { BaseAddress = host.ProxyAddresses[0] };
    }

    public GatewayHost Host { get; }

    public HttpClient Proxy { get; }

    public static async Task<SessionGateway> StartAsync(Func<int, string> declarativeConfig, SessionMemoryStore? store = null, SessionClock? clock = null)
    {
        var upstream = await SessionUpstream.StartAsync();
        var prefix = Directory.CreateTempSubdirectory("woodrun-session-tests-").FullName;
        var loaded = new WoodRunConfigurationLoader().Load(overrides: new Dictionary<string, ConfigurationValue>
        {
            ["prefix"] = prefix,
            ["database"] = "off",
            ["proxy_listen"] = "127.0.0.1:0",
            ["admin_listen"] = "off",
            ["status_listen"] = "off",
            ["plugins"] = LoadedPlugins,
            ["declarative_config_string"] = declarativeConfig(upstream.Port),
        });
        var configuration = loaded.Configuration ?? throw new InvalidOperationException(loaded.Error);
        var plugins = new GatewayPlugins(services => Plugins(services, store, clock));
        var created = GatewayNodeFactory.Create(configuration, plugins);
        var node = created.Node ?? throw new InvalidOperationException(created.Error);
        var host = await GatewayHost.StartAsync(configuration, node, plugins, TestContext.Current.CancellationToken);
        return new SessionGateway(prefix, upstream, host);
    }

    public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string host, params (string Name, string Value)[] headers)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Host = host;
        foreach (var (name, value) in headers)
        {
            request.Headers.TryAddWithoutValidation(name, value);
        }

        var response = await Proxy.SendAsync(request, TestContext.Current.CancellationToken);
        await response.Content.LoadIntoBufferAsync(TestContext.Current.CancellationToken);
        return response;
    }

    public static IReadOnlyList<string> SetCookies(HttpResponseMessage response) =>
        response.Headers.TryGetValues("Set-Cookie", out var values) ? [.. values] : [];

    public static async Task<JsonObject> UpstreamHeadersAsync(HttpResponseMessage response) =>
        JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!["headers"]!.AsObject();

    public static string? Header(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values) ? values.First() : null;

    public async ValueTask DisposeAsync()
    {
        Proxy.Dispose();
        await Host.DisposeAsync();
        await _upstream.DisposeAsync();
        Directory.Delete(_prefix, recursive: true);
    }

    private static IReadOnlyList<IPluginDefinition> Plugins(PluginServices services, SessionMemoryStore? store, SessionClock? clock)
    {
        var sessionServices = services with
        {
            Sessions = store ?? services.Sessions,
            TimeProvider = clock ?? services.TimeProvider,
        };
        return
        [
            .. BundledPlugins.Create(services).Where(static definition => definition.Name != SessionPluginName),
            new SessionDefinition(sessionServices),
            new SessionCtxCheckerDefinition(),
        ];
    }
}
