using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using WoodRun.Configuration;
using WoodRun.Host.Hosting;

namespace WoodRun.Plugins.Traffic.Tests.BotDetection;

internal sealed class BotDetectionGateway : IAsyncDisposable
{
    private const string ProxyListen = "127.0.0.1:0, 127.0.0.1:0 http2";
    private const string GrpcPath = "/hello.HelloService/SayHello";

    private static readonly byte[] _greeting = [0, 0, 0, 0, 8, 10, 6, .. "world!"u8];

    private readonly string _prefix;
    private readonly GatewayHost _host;

    private BotDetectionGateway(string prefix, GatewayHost host)
    {
        _prefix = prefix;
        _host = host;
        Proxy = new HttpClient { BaseAddress = host.ProxyAddresses[0] };
        Admin = new HttpClient { BaseAddress = host.AdminAddresses[0] };
    }

    public HttpClient Proxy { get; }

    public HttpClient Admin { get; }

    public static async Task<BotDetectionGateway> StartAsync(string declarativeConfig)
    {
        var prefix = Directory.CreateTempSubdirectory("woodrun-bot-detection-tests-").FullName;
        var loaded = new WoodRunConfigurationLoader().Load(overrides: new Dictionary<string, ConfigurationValue>
        {
            ["prefix"] = prefix,
            ["database"] = "off",
            ["proxy_listen"] = ProxyListen,
            ["admin_listen"] = "127.0.0.1:0",
            ["status_listen"] = "off",
            ["stream_listen"] = "off",
            ["declarative_config_string"] = declarativeConfig,
        });
        var configuration = loaded.Configuration ?? throw new InvalidOperationException(loaded.Error);
        var created = GatewayNodeFactory.Create(configuration, GatewayPlugins.Bundled);
        var node = created.Node ?? throw new InvalidOperationException(created.Error);
        return new BotDetectionGateway(prefix, await GatewayHost.StartAsync(configuration, node, GatewayPlugins.Bundled, Token));
    }

    public async Task<(HttpStatusCode Status, string Body)> GetAsync(string host, params string[] userAgents)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/request");
        request.Headers.Host = host;
        foreach (var userAgent in userAgents)
        {
            request.Headers.TryAddWithoutValidation("User-Agent", userAgent);
        }

        using var response = await Proxy.SendAsync(request, Token);
        return (response.StatusCode, await response.Content.ReadAsStringAsync(Token));
    }

    public async Task<string> SendRawAsync(string request)
    {
        using var client = new System.Net.Sockets.TcpClient();
        var proxy = _host.ProxyAddresses[0];
        await client.ConnectAsync(proxy.Host, proxy.Port, Token);
        await using var stream = client.GetStream();
        await stream.WriteAsync(System.Text.Encoding.ASCII.GetBytes(request), Token);
        using var reader = new StreamReader(stream, System.Text.Encoding.ASCII);
        return await reader.ReadToEndAsync(Token);
    }

    public async Task<string?> GrpcAsync(string authority, string? userAgent = null)
    {
        using var client = new HttpClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(_host.ProxyAddresses[1], GrpcPath))
        {
            Version = HttpVersion.Version20,
            VersionPolicy = HttpVersionPolicy.RequestVersionExact,
            Content = new ByteArrayContent(_greeting),
        };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/grpc");
        request.Headers.Host = authority;
        request.Headers.TryAddWithoutValidation("te", "trailers");
        if (userAgent is not null)
        {
            request.Headers.TryAddWithoutValidation("User-Agent", userAgent);
        }

        using var response = await client.SendAsync(request, Token);
        await response.Content.ReadAsByteArrayAsync(Token);
        return response.TrailingHeaders.TryGetValues("grpc-status", out var trailer) ? trailer.Single()
            : response.Headers.TryGetValues("grpc-status", out var header) ? header.Single() : null;
    }

    public async Task<HttpStatusCode> ReloadAsync(string declarativeConfig)
    {
        using var response = await Admin.PostAsJsonAsync("/config", new BotDetectionReload(declarativeConfig), Token);
        return response.StatusCode;
    }

    public async ValueTask DisposeAsync()
    {
        Proxy.Dispose();
        Admin.Dispose();
        await _host.DisposeAsync();
        Directory.Delete(_prefix, recursive: true);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;
}
