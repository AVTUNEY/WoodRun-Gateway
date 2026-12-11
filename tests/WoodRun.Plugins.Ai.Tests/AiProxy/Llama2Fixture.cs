using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class Llama2Fixture : IAsyncLifetime
{
    public const string StreamPluginId = "3f0a2c55-5c7a-4b8e-8f55-0b3c8f2a8f11";

    private const string Chat = "llm/v1/chat";
    private const string Completions = "llm/v1/completions";
    private const string Everything = """{"log_payloads":true,"log_statistics":true}""";

    private FakeOpenAi? _upstream;
    private AiGateway? _gateway;

    internal AiLogFile StreamLog { get; } = new();

    internal FakeOpenAi Upstream => _upstream!;

    internal AiGateway Gateway => _gateway!;

    public async ValueTask InitializeAsync()
    {
        _upstream = await FakeOpenAi.StartAsync(Llama2FakeRoutes.ReplyAsync);
        var completions = _upstream.Url("/raw/llm/v1/completions");
        _gateway = await AiGateway.StartAsync(AiConfig.Declarative(
            AiConfig.Route("/raw/llm/v1/chat/completions", AiConfig.AiProxy(AiConfig.Plugin(Chat, Auth(null), Model("raw", _upstream.Url("/raw/llm/v1/chat"))))),
            AiConfig.Route("/raw/llm/v1/completions", AiConfig.AiProxy(AiConfig.Plugin(Completions, Auth(true), Model("raw", completions)))),
            AiConfig.Route("/raw/llm/v1/completions-no-allow-override", AiConfig.AiProxy(AiConfig.Plugin(Completions, Auth(false), Model("raw", completions)))),
            AiConfig.Route("/ollama/llm/v1/chat/stream", AiConfig.AiProxy(AiConfig.Plugin(Chat, Auth(null), Model("ollama", _upstream.Url("/ollama/api/chat")), Everything), StreamPluginId), AiConfig.FileLog(StreamLog.Path))));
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

        StreamLog.Dispose();
    }

    private static string Auth(bool? allowOverride) => allowOverride is { } allow
        ? $$"""{"header_name":"Authorization","header_value":"Bearer llama2-key","allow_override":{{(allow ? "true" : "false")}}}"""
        : """{"header_name":"Authorization","header_value":"Bearer llama2-key"}""";

    private static string Model(string format, string upstreamUrl) =>
        $$$"""{"name":"llama-2-7b-chat-hf","provider":"llama2","options":{"max_tokens":256,"temperature":1.0,"llama2_format":"{{{format}}}","upstream_url":"{{{upstreamUrl}}}"}}""";
}
