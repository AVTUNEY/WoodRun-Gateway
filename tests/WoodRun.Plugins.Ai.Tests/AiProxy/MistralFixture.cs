using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class MistralFixture : IAsyncLifetime
{
    private const string Chat = "llm/v1/chat";
    private const string Completions = "llm/v1/completions";

    private FakeOpenAi? _upstream;
    private AiGateway? _gateway;

    internal FakeOpenAi Upstream => _upstream!;

    internal AiGateway Gateway => _gateway!;

    public async ValueTask InitializeAsync()
    {
        _upstream = await FakeOpenAi.StartAsync(MistralFakeRoutes.ReplyAsync);
        var chat = _upstream.Url("/v1/chat/completions");
        var completions = _upstream.Url("/v1/completions");
        _gateway = await AiGateway.StartAsync(AiConfig.Declarative(
            AiConfig.Route("/mistral/llm/v1/chat/good", AiConfig.AiProxy(AiConfig.Plugin(Chat, Auth("Bearer mistral-key", true), Model("openai", chat)))),
            AiConfig.Route("/mistral/llm/v1/chat/good-no-allow-override", AiConfig.AiProxy(AiConfig.Plugin(Chat, Auth("Bearer mistral-key", false), Model("openai", chat)))),
            AiConfig.Route("/mistral/llm/v1/completions/good", AiConfig.AiProxy(AiConfig.Plugin(Completions, Auth("Bearer mistral-key"), Model("openai", completions)))),
            AiConfig.Route("/mistral/llm/v1/chat/unauthorized", AiConfig.AiProxy(AiConfig.Plugin(Chat, Auth("Bearer wrong-key"), Model("openai", chat)))),
            AiConfig.Route("/mistral/ollama/llm/v1/chat/good", AiConfig.AiProxy(AiConfig.Plugin(Chat, Auth("Bearer mistral-key"), Model("ollama", _upstream.Url("/api/chat")))))));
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

    private static string Auth(string value, bool? allowOverride = null) => allowOverride is { } allow
        ? $$"""{"header_name":"Authorization","header_value":"{{value}}","allow_override":{{(allow ? "true" : "false")}}}"""
        : $$"""{"header_name":"Authorization","header_value":"{{value}}"}""";

    private static string Model(string format, string upstreamUrl) =>
        $$$"""{"name":"mistralai/Mistral-7B-Instruct-v0.1-instruct","provider":"mistral","options":{"max_tokens":256,"temperature":1.0,"mistral_format":"{{{format}}}","upstream_url":"{{{upstreamUrl}}}"}}""";
}
