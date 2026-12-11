using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class OpenAiStreamingFixture : IAsyncLifetime
{
    private FakeOpenAi? _upstream;
    private AiGateway? _gateway;

    internal AiLogFile PayloadsLog { get; } = new();

    internal AiGateway Gateway => _gateway!;

    public async ValueTask InitializeAsync()
    {
        _upstream = await FakeOpenAi.StartAsync();
        var everything = """{"log_payloads":true,"log_statistics":true}""";
        _gateway = await AiGateway.StartAsync(AiConfig.Declarative(
            AiConfig.Route("/openai/llm/v1/chat/good", Plugin("good")),
            AiConfig.Route("/openai/llm/v1/chat/partial", AiConfig.AiProxy(AiConfig.Plugin("llm/v1/chat", AiConfig.HeaderAuth, Model("partial"), everything), OpenAiRoutes.StatsPluginId), AiConfig.FileLog(PayloadsLog.Path)),
            AiConfig.Route("/openai/llm/v1/chat/bad", Plugin("bad"))));
    }

    public async ValueTask DisposeAsync()
    {
        if (_gateway is not null)
        {
            await _gateway.DisposeAsync();
        }

        if (_upstream is not null)
        {
            await _upstream.DisposeAsync();
        }

        PayloadsLog.Dispose();
    }

    private string Plugin(string name) => AiConfig.AiProxy(AiConfig.Plugin("llm/v1/chat", AiConfig.HeaderAuth, Model(name)));

    private string Model(string name) => AiConfig.Model("gpt-3.5-turbo", _upstream!.Url("/openai/llm/v1/chat/" + name), costs: true);
}
