namespace WoodRun.Plugins.Observability.Tests.Support;

internal sealed class ZipkinIntegration(ZipkinGateway gateway, ZipkinCollector collector, ZipkinUpstream upstream, ZipkinUpstream grpc, ZipkinStreamEcho stream) : IAsyncDisposable
{
    public ZipkinGateway Gateway { get; } = gateway;

    public ZipkinCollector Collector { get; } = collector;

    public ZipkinUpstream Upstream { get; } = upstream;

    public ZipkinUpstream GrpcUpstream { get; } = grpc;

    public ZipkinStreamEcho StreamEcho { get; } = stream;

    public static Task<ZipkinIntegration> StartAsync(bool newPropagation, int byteCount) =>
        StartAsync((endpoint, ports) => ZipkinIntegrationConfig.Build(newPropagation, byteCount, endpoint, ports));

    public static async Task<ZipkinIntegration> StartAsync(Func<string, ZipkinIntegrationPorts, string> build)
    {
        var collector = await ZipkinCollector.StartAsync();
        var upstream = await ZipkinUpstream.StartHttpAsync();
        var grpc = await ZipkinUpstream.StartGrpcAsync();
        var stream = new ZipkinStreamEcho();
        var ports = new ZipkinIntegrationPorts(upstream.Port, grpc.Port, stream.Port);
        var config = build(collector.Endpoint, ports);
        var gateway = await ZipkinGateway.StartAsync(config, ZipkinGateway.StreamListen);
        return new ZipkinIntegration(gateway, collector, upstream, grpc, stream);
    }

    public Task<ZipkinProxyResponse> GetAsync(string? host, string path, params (string Name, string Value)[] headers) =>
        ZipkinRequests.GetAsync(Gateway.Proxy, host, path, headers);

    public async ValueTask DisposeAsync()
    {
        await Gateway.DisposeAsync();
        await StreamEcho.DisposeAsync();
        await GrpcUpstream.DisposeAsync();
        await Upstream.DisposeAsync();
        await Collector.DisposeAsync();
    }
}
