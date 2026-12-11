using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class GeminiStreamingFixture : IAsyncLifetime
{
    private FakeGemini? _upstream;
    private AiGateway? _gateway;

    internal FakeGemini Upstream => _upstream!;

    internal AiGateway Gateway => _gateway!;

    public async ValueTask InitializeAsync()
    {
        _upstream = await FakeGemini.StartAsync();
        var url = _upstream.Url(FakeGemini.FunctionsPath);
        _gateway = await AiGateway.StartAsync(AiConfig.Declarative(
            AiConfig.Route("/gemini/llm/v1/chat/functions/good", AiConfig.AiProxy(Plugin(url, ""))),
            AiConfig.Route("/gemini-native/llm/v1/chat/functions/good", AiConfig.AiProxy(Plugin(url, ",\"llm_format\":\"gemini\"")))));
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

    private static string Plugin(string url, string extra) => AiConfig.Plugin(
        "llm/v1/chat",
        """{"header_name":"x-goog-api-key","header_value":"123","allow_override":false}""",
        $$$"""{"name":"gemini-1.5-flash","provider":"gemini","options":{"max_tokens":512,"temperature":0.6,"upstream_url":"{{{url}}}","input_cost":20.0,"output_cost":20.0}}""",
        """{"log_payloads":false,"log_statistics":true}""",
        extra);
}
