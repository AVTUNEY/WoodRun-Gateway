using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class OpenAiEncodingFixture : IAsyncLifetime
{
    private FakeOpenAi? _upstream;
    private AiGateway? _gateway;

    internal AiGateway Gateway => _gateway!;

    public async ValueTask InitializeAsync()
    {
        _upstream = await FakeOpenAi.StartAsync();
        var model = string.Concat("{\"name\":\"gpt-4\",\"provider\":\"openai\",\"options\":{\"max_tokens\":256,\"temperature\":1.0,\"upstream_url\":\"", _upstream.Url("/v1/chat/completions"), "\"}}");
        var plugin = AiConfig.AiProxy(AiConfig.Plugin("llm/v1/chat", AiConfig.HeaderAuth, model));
        _gateway = await AiGateway.StartAsync(AiConfig.Declarative(AiConfig.Route("/openai/llm/v1/chat", plugin)));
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
    }
}
