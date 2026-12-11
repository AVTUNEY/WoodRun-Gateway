using System.Text;
using BenchmarkDotNet.Attributes;

namespace WoodRun.Benchmarks.Plugins;

[MemoryDiagnoser]
public class PluginOverheadBenchmarks
{
    private BenchmarkUpstream _upstream = null!;
    private BenchmarkGrpcUpstream _grpcUpstream = null!;
    private BenchmarkDiscardSink _logSink = null!;
    private BenchmarkLdapServer _ldap = null!;
    private BenchmarkGateway _gateway = null!;
    private PluginScenario _scenario = null!;

    [ParamsSource(nameof(Plugins))]
    public string Plugin { get; set; } = "none";

    public static IEnumerable<string> Plugins() => PluginScenarios.Names;

    [GlobalSetup]
    public async Task SetupAsync()
    {
        _upstream = await BenchmarkUpstream.StartAsync();
        _grpcUpstream = await BenchmarkGrpcUpstream.StartAsync();
        _logSink = BenchmarkDiscardSink.Start();
        _ldap = BenchmarkLdapServer.Start();
        _scenario = PluginScenarios.For(Plugin, _upstream.Port, _logSink.Port, _logSink.UdpPort, _ldap.Port, _grpcUpstream);
        _gateway = await BenchmarkGateway.StartAsync(PluginScenarios.Config(_scenario, _upstream.Port), _scenario.Instrumentations);
        var status = await ProxyAsync();
        if (status is < 200 or >= 400)
        {
            throw new InvalidOperationException($"scenario {Plugin} answered {status}");
        }
    }

    [GlobalCleanup]
    public async Task CleanupAsync()
    {
        await _gateway.DisposeAsync();
        await _upstream.DisposeAsync();
        await _grpcUpstream.DisposeAsync();
        await _logSink.DisposeAsync();
        await _ldap.DisposeAsync();
    }

    [Benchmark]
    public Task<int> ProxyAsync() => SendAsync(_gateway.Proxy, _scenario);

    private static async Task<int> SendAsync(HttpClient client, PluginScenario scenario)
    {
        using var request = new HttpRequestMessage(scenario.Body is null ? HttpMethod.Get : HttpMethod.Post, scenario.Path);
        if (scenario.Body is not null)
        {
            request.Content = new ByteArrayContent(scenario.Body);
            request.Content.Headers.TryAddWithoutValidation("Content-Type", scenario.ContentType);
        }

        foreach (var (name, value) in scenario.Headers)
        {
            request.Headers.TryAddWithoutValidation(name, value);
        }

        using var response = await client.SendAsync(request);
        await response.Content.ReadAsByteArrayAsync();
        return (int)response.StatusCode;
    }
}
