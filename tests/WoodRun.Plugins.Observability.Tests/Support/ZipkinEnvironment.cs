namespace WoodRun.Plugins.Observability.Tests.Support;

internal sealed class ZipkinEnvironment(ZipkinCollector collector, ZipkinUpstream upstream, ZipkinGateway gateway) : IAsyncDisposable
{
    public ZipkinCollector Collector { get; } = collector;

    public ZipkinUpstream Upstream { get; } = upstream;

    public ZipkinGateway Gateway { get; } = gateway;

    public static async Task<ZipkinEnvironment> StartAsync(Func<string, int, string> config, IReadOnlyDictionary<string, string>? settings = null)
    {
        var collector = await ZipkinCollector.StartAsync();
        var upstream = await ZipkinUpstream.StartHttpAsync();
        var gateway = await ZipkinGateway.StartAsync(config(collector.Endpoint, upstream.Port), settings: settings);
        return new ZipkinEnvironment(collector, upstream, gateway);
    }

    public Task<ZipkinProxyResponse> GetAsync(string? host, string path, params (string Name, string Value)[] headers) =>
        ZipkinRequests.GetAsync(Gateway.Proxy, host, path, headers);

    public async ValueTask DisposeAsync()
    {
        await Gateway.DisposeAsync();
        await Upstream.DisposeAsync();
        await Collector.DisposeAsync();
    }
}
