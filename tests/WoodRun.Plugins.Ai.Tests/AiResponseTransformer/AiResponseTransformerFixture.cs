using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiResponseTransformer;

public sealed class AiResponseTransformerFixture : IAsyncLifetime
{
    public const string FlatPluginId = "da587462-a802-4c22-931a-e6a92c5866d1";

    private const string Name = "ai-response-transformer";
    private const string ParseInstructions = ",\"parse_llm_response_json_instructions\":true";
    private const string ExtractPattern = ",\"transformation_extract_pattern\":\"\\\\{((.|\\n)*)\\\\}\"";

    private AiEnvironment? _environment;

    internal AiLogFile StatsLog { get; } = new();

    internal AiEnvironment Environment => _environment!;

    public async ValueTask InitializeAsync() => _environment = await AiEnvironment.StartAsync(Config);

    public async ValueTask DisposeAsync()
    {
        if (_environment is not null)
        {
            await _environment.DisposeAsync();
        }

        StatsLog.Dispose();
    }

    private string Config(FakeOpenAi upstream) => AiConfig.Declarative(
        AiEnvironment.EchoUrl(upstream),
        AiConfig.Route("/echo-parse-instructions", Plugin(AiTransformerConfigs.OpenAi(upstream.Url("/instructions")), ParseInstructions)),
        AiConfig.Route("/echo-flat", Plugin(AiTransformerConfigs.OpenAi(upstream.Url("/flat"), statistics: true, costs: true), "", FlatPluginId), AiConfig.FileLog(StatsLog.Path)),
        AiConfig.Route("/echo-bad-instructions", Plugin(AiTransformerConfigs.OpenAi(upstream.Url("/badinstructions")), ParseInstructions)),
        AiConfig.Route("/echo-bad-instructions-parse-out", Plugin(AiTransformerConfigs.OpenAi(upstream.Url("/badinstructions")), ParseInstructions + ExtractPattern)),
        AiConfig.Route("/echo-bad-request", Plugin(AiTransformerConfigs.OpenAi(upstream.Url("/badrequest")))),
        AiConfig.Route("/echo-fails-safety", Plugin(AiTransformerConfigs.Gemini(upstream.Url("/failssafety"), 10.0, 0.5))),
        AiConfig.Route("/echo-internal-server-error", Plugin(AiTransformerConfigs.OpenAi(upstream.Url("/internalservererror")))));

    private static string Plugin(string llm, string extra = "", string? id = null) =>
        AiTransformerConfigs.Plugin(Name, AiResponseTransformerExpectations.SystemPrompt, llm, extra, id);
}
