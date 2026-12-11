using WoodRun.Pdk.Plugins;

namespace WoodRun.Plugins.Ai.Tests.Support;

internal sealed class AiEnvironment(FakeOpenAi upstream, AiGateway gateway) : IAsyncDisposable
{
    public FakeOpenAi Upstream { get; } = upstream;

    public AiGateway Gateway { get; } = gateway;

    public HttpClient Proxy => Gateway.Proxy;

    public static async Task<AiEnvironment> StartAsync(Func<FakeOpenAi, string> config, params IReadOnlyList<IPluginDefinition> extraPlugins)
    {
        var upstream = await FakeOpenAi.StartAsync();
        try
        {
            return new AiEnvironment(upstream, await AiGateway.StartAsync(config(upstream), extraPlugins));
        }
        catch
        {
            await upstream.DisposeAsync();
            throw;
        }
    }

    public static Uri EchoUrl(FakeOpenAi upstream) => new(upstream.Url(FakeOpenAiTransformerRoutes.EchoPath));

    public async ValueTask DisposeAsync()
    {
        await Gateway.DisposeAsync();
        await Upstream.DisposeAsync();
    }
}
