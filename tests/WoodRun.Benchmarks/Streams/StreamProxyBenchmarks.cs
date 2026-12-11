using System.Net.Sockets;
using BenchmarkDotNet.Attributes;
using WoodRun.Configuration;
using WoodRun.Host.Hosting;

namespace WoodRun.Benchmarks.Streams;

[MemoryDiagnoser]
public class StreamProxyBenchmarks : IAsyncDisposable, IDisposable
{
    private const int PayloadSize = 1024;

    private readonly byte[] _payload = new byte[PayloadSize];
    private readonly byte[] _reply = new byte[PayloadSize];
    private BenchmarkStreamUpstream _upstream = null!;
    private GatewayHost _host = null!;
    private string _prefix = "";
    private Uri _stream = null!;
    private TcpClient _direct = null!;
    private TcpClient _proxied = null!;

    [GlobalSetup]
    public async Task SetupAsync()
    {
        _upstream = new BenchmarkStreamUpstream();
        _prefix = Directory.CreateTempSubdirectory("woodrun-stream-benchmarks-").FullName;
        _host = await StartGatewayAsync(_prefix, _upstream.Port);
        _stream = _host.StreamAddresses[0];
        _direct = await ConnectAsync("127.0.0.1", _upstream.Port);
        _proxied = await ConnectAsync(_stream.Host, _stream.Port);
    }

    [GlobalCleanup]
    public async Task CleanupAsync() => await DisposeAsync();

    public async ValueTask DisposeAsync()
    {
        Dispose();
        await _host.DisposeAsync();
        await _upstream.DisposeAsync();
        Directory.Delete(_prefix, recursive: true);
        GC.SuppressFinalize(this);
    }

    public void Dispose()
    {
        _direct.Dispose();
        _proxied.Dispose();
        GC.SuppressFinalize(this);
    }

    [Benchmark(Baseline = true)]
    public Task DirectRoundTripAsync() => RoundTripAsync(_direct);

    [Benchmark]
    public Task ProxiedRoundTripAsync() => RoundTripAsync(_proxied);

    private async Task RoundTripAsync(TcpClient client)
    {
        var stream = client.GetStream();
        await stream.WriteAsync(_payload);
        var received = 0;
        while (received < PayloadSize)
        {
            received += await stream.ReadAsync(_reply.AsMemory(received));
        }
    }

    private static async Task<TcpClient> ConnectAsync(string host, int port)
    {
        var client = new TcpClient { NoDelay = true };
        await client.ConnectAsync(host, port);
        return client;
    }

    private static async Task<GatewayHost> StartGatewayAsync(string prefix, int upstreamPort)
    {
        var loaded = new WoodRunConfigurationLoader().Load(overrides: new Dictionary<string, ConfigurationValue>
        {
            ["prefix"] = prefix,
            ["database"] = "off",
            ["proxy_listen"] = "off",
            ["admin_listen"] = "off",
            ["status_listen"] = "off",
            ["stream_listen"] = "127.0.0.1:0",
            ["declarative_config_string"] = $$"""
                _format_version: "3.0"
                services:
                - name: echo
                  url: tcp://127.0.0.1:{{upstreamPort}}
                  routes:
                  - name: echo
                    protocols: [tcp]
                    sources: [{ip: 127.0.0.1}]
                """,
        });
        var configuration = loaded.Configuration ?? throw new InvalidOperationException(loaded.Error);
        var created = GatewayNodeFactory.Create(configuration, GatewayPlugins.Bundled);
        var node = created.Node ?? throw new InvalidOperationException(created.Error);
        return await GatewayHost.StartAsync(configuration, node, GatewayPlugins.Bundled);
    }
}
