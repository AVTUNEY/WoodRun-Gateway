using System.Net;
using System.Net.Http.Headers;
using WoodRun.Configuration;
using WoodRun.Host.Hosting;
using WoodRun.Pdk.Plugins;
using WoodRun.Plugins.Traffic.ResponseRatelimiting;

namespace WoodRun.Plugins.Traffic.Tests.ResponseRatelimiting;

internal sealed class ResponseRatelimitingGateway : IAsyncDisposable
{
    private const string ProxyListen = "127.0.0.1:0, 127.0.0.1:0 http2";
    private const string GrpcPath = "/hello.HelloService/SayHello";

    private static readonly byte[] _greeting = [0, 0, 0, 0, 8, 10, 6, .. "world!"u8];
    private static readonly TimeSpan _waitLimit = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan _pollInterval = TimeSpan.FromMilliseconds(20);

    private readonly string _prefix;
    private readonly GatewayHost _host;
    private readonly HttpClient _proxy;

    private ResponseRatelimitingGateway(string prefix, GatewayHost host, ResponseRatelimitingClock clock, ResponseRatelimitingClusterCounters counters)
    {
        _prefix = prefix;
        _host = host;
        _proxy = new HttpClient { BaseAddress = host.ProxyAddresses[0] };
        Clock = clock;
        ClusterCounters = counters;
    }

    public ResponseRatelimitingClock Clock { get; }

    public ResponseRatelimitingClusterCounters ClusterCounters { get; }

    public static async Task<ResponseRatelimitingGateway> StartAsync(string declarativeConfig)
    {
        var prefix = Directory.CreateTempSubdirectory("woodrun-response-ratelimiting-tests-").FullName;
        var loaded = new WoodRunConfigurationLoader().Load(overrides: new Dictionary<string, ConfigurationValue>
        {
            ["prefix"] = prefix,
            ["database"] = "off",
            ["proxy_listen"] = ProxyListen,
            ["admin_listen"] = "off",
            ["status_listen"] = "off",
            ["stream_listen"] = "off",
            ["declarative_config_string"] = declarativeConfig,
        });
        var configuration = loaded.Configuration ?? throw new InvalidOperationException(loaded.Error);
        var clock = new ResponseRatelimitingClock();
        var counters = new ResponseRatelimitingClusterCounters();
        var plugins = new GatewayPlugins(services => Plugins(services, clock, counters));
        var created = GatewayNodeFactory.Create(configuration, plugins);
        var node = created.Node ?? throw new InvalidOperationException(created.Error);
        return new ResponseRatelimitingGateway(prefix, await GatewayHost.StartAsync(configuration, node, plugins, Token), clock, counters);
    }

    public static string Limit(string increments) => "/response-headers?x-woodrun-limit=" + Uri.EscapeDataString(increments);

    public async Task<ResponseRatelimitingResponse> GetAsync(string host, string path)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Host = host;
        using var response = await _proxy.SendAsync(request, Token);
        var headers = response.Headers.Concat(response.Content.Headers)
            .ToDictionary(static header => header.Key.ToLowerInvariant(), static header => string.Join(", ", header.Value), StringComparer.Ordinal);
        return new ResponseRatelimitingResponse(response.StatusCode, headers, await response.Content.ReadAsStringAsync(Token));
    }

    public async Task<ResponseRatelimitingResponse> WaitForRemainingAsync(string host, string path, IReadOnlyDictionary<string, double> expected, HttpStatusCode status = HttpStatusCode.OK)
    {
        var deadline = DateTimeOffset.UtcNow + _waitLimit;
        while (true)
        {
            var response = await GetAsync(host, path);
            var settled = response.Status == status && (status != HttpStatusCode.OK || expected.All(pair => response.Number(pair.Key) == pair.Value));
            if (settled)
            {
                return response;
            }

            Assert.True(DateTimeOffset.UtcNow < deadline, $"remaining counters never reached the expected values; last response {(int)response.Status}: {string.Join(", ", response.Headers)}");
            await Task.Delay(_pollInterval, Token);
        }
    }

    public async Task<IReadOnlyDictionary<string, string>> GrpcHeadersAsync()
    {
        using var client = new HttpClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(_host.ProxyAddresses[1], GrpcPath))
        {
            Version = HttpVersion.Version20,
            VersionPolicy = HttpVersionPolicy.RequestVersionExact,
            Content = new ByteArrayContent(_greeting),
        };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/grpc");
        request.Headers.TryAddWithoutValidation("te", "trailers");
        using var response = await client.SendAsync(request, Token);
        await response.Content.ReadAsByteArrayAsync(Token);
        return response.Headers.ToDictionary(static header => header.Key.ToLowerInvariant(), static header => string.Join(", ", header.Value), StringComparer.Ordinal);
    }

    public async ValueTask DisposeAsync()
    {
        _proxy.Dispose();
        await _host.DisposeAsync();
        Directory.Delete(_prefix, recursive: true);
    }

    private static IReadOnlyList<IPluginDefinition> Plugins(PluginServices services, ResponseRatelimitingClock clock, ResponseRatelimitingClusterCounters counters) =>
    [
        .. BundledPlugins.Create(services).Select(definition => definition is ResponseRatelimitingDefinition ? new ResponseRatelimitingClockedDefinition(definition, clock, counters) : definition),
    ];

    private static CancellationToken Token => TestContext.Current.CancellationToken;
}
