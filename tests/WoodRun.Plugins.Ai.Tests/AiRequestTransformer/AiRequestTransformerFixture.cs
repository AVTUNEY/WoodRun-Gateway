using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiRequestTransformer;

public sealed class AiRequestTransformerFixture : IAsyncLifetime
{
    public const string OpenAiPluginId = "71083e79-4921-4f9f-97a4-ee7810b6cd8a";
    public const string GeminiPluginId = "71083e79-4921-4f9f-97a4-ee7810b6cd8b";

    private const string Name = "ai-request-transformer";
    private const string SystemPrompt = "You are a mathematician. Multiply all numbers in my JSON request, by 2.";

    private AiEnvironment? _environment;

    internal AiLogFile StatsLog { get; } = new();

    internal AiLogFile GeminiStatsLog { get; } = new();

    internal AiEnvironment Environment => _environment!;

    public async ValueTask InitializeAsync() => _environment = await AiEnvironment.StartAsync(Config);

    public async ValueTask DisposeAsync()
    {
        if (_environment is not null)
        {
            await _environment.DisposeAsync();
        }

        StatsLog.Dispose();
        GeminiStatsLog.Dispose();
    }

    private string Config(FakeOpenAi upstream) => AiConfig.Declarative(
        AiEnvironment.EchoUrl(upstream),
        AiConfig.Route("/echo-flat", Plugin(AiTransformerConfigs.OpenAi(upstream.Url("/flat"), statistics: true, costs: true), OpenAiPluginId), AiConfig.FileLog(StatsLog.Path)),
        AiConfig.Route("/gemini-echo-flat", Plugin(AiTransformerConfigs.Gemini(upstream.Url("/geminiflat"), 20.0, 0.6), GeminiPluginId), AiConfig.FileLog(GeminiStatsLog.Path)),
        AiConfig.Route("/echo-bad-request", Plugin(AiTransformerConfigs.OpenAi(upstream.Url("/badrequest")))),
        AiConfig.Route("/echo-fails-safety", Plugin(AiTransformerConfigs.Gemini(upstream.Url("/failssafety"), 10.0, 0.5))),
        AiConfig.Route("/echo-internal-server-error", Plugin(AiTransformerConfigs.OpenAi(upstream.Url("/internalservererror")))));

    private static string Plugin(string llm, string? id = null) => AiTransformerConfigs.Plugin(Name, SystemPrompt, llm, id: id);
}
