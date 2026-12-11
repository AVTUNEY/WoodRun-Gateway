using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

internal static class OpenAiRoutes
{
    public const string StatsPluginId = "6e7c40f6-ce96-48e4-a366-d109c169e444";

    private const string Chat = "llm/v1/chat";
    private const string Completions = "llm/v1/completions";
    private const string Stats = """{"log_payloads":false,"log_statistics":true}""";
    private const string Everything = """{"log_payloads":true,"log_statistics":true}""";

    public static string Config(FakeOpenAi upstream, AiLogFile statsLog, AiLogFile noStatsLog, AiLogFile payloadsLog)
    {
        var chatGood = upstream.Url("/llm/v1/chat/good");
        var completionsGood = upstream.Url("/llm/v1/completions/good");
        return AiConfig.Declarative(
            AiConfig.Route("/openai/llm/v1/chat/good", AiConfig.AiProxy(AiConfig.Plugin(Chat, Auth("Bearer openai-key", true), AiConfig.Model("gpt-3.5-turbo", chatGood, costs: true), Stats), StatsPluginId), AiConfig.FileLog(statsLog.Path)),
            AiConfig.Route("/openai/llm/v1/chat/good-no-allow-override", AiConfig.AiProxy(AiConfig.Plugin(Chat, Auth("Bearer openai-key", false), AiConfig.Model("gpt-3.5-turbo", chatGood, costs: true), Stats))),
            AiConfig.Route("/openai/llm/v1/chat/good-without-stats", AiConfig.AiProxy(AiConfig.Plugin(Chat, AiConfig.HeaderAuth, AiConfig.Model("gpt-3.5-turbo", chatGood))), AiConfig.FileLog(noStatsLog.Path)),
            AiConfig.Route("/openai/llm/v1/chat/good-with-payloads", AiConfig.AiProxy(AiConfig.Plugin(Chat, AiConfig.HeaderAuth, AiConfig.Model("gpt-3.5-turbo", chatGood), Everything)), AiConfig.FileLog(payloadsLog.Path)),
            AiConfig.Route("/openai/llm/v1/chat/bad_upstream_response", AiConfig.AiProxy(AiConfig.Plugin(Chat, AiConfig.HeaderAuth, AiConfig.Model("gpt-3.5-turbo", upstream.Url("/llm/v1/chat/bad_upstream_response"))))),
            AiConfig.Route("/openai/llm/v1/completions/good", AiConfig.AiProxy(AiConfig.Plugin(Completions, AiConfig.HeaderAuth, AiConfig.Model("gpt-3.5-turbo-instruct", completionsGood)))),
            AiConfig.Route("/openai/llm/v1/completions/query-param-auth", AiConfig.AiProxy(AiConfig.Plugin(Completions, Param("query", true), AiConfig.Model("gpt-3.5-turbo-instruct", completionsGood)))),
            AiConfig.Route("/openai/llm/v1/completions/query-param-auth-no-allow-override", AiConfig.AiProxy(AiConfig.Plugin(Completions, Param("query", false), AiConfig.Model("gpt-3.5-turbo-instruct", completionsGood)))),
            AiConfig.Route("/llm/v1/embeddings/good", AiConfig.AiProxy(string.Concat("{\"route_type\":\"preserve\",\"auth\":", AiConfig.HeaderAuth, ",\"model\":{\"provider\":\"openai\",\"options\":{\"upstream_url\":\"", upstream.Url("/whatever/doesnt/matter"), "\"}}}"))),
            AiConfig.Route("/openai/llm/v1/chat/good-no-model-param", AiConfig.AiProxy(AiConfig.Plugin(Chat, AiConfig.HeaderAuth, AiConfig.Model(null, chatGood)))),
            AiConfig.Route("/openai/llm/v1/completions/post-body-auth", AiConfig.AiProxy(AiConfig.Plugin(Completions, Param("body", true), AiConfig.Model("gpt-3.5-turbo-instruct", completionsGood)))),
            AiConfig.Route("/openai/llm/v1/completions/post-body-auth-no-allow-override", AiConfig.AiProxy(AiConfig.Plugin(Completions, Param("body", false), AiConfig.Model("gpt-3.5-turbo-instruct", completionsGood)))),
            AiConfig.Route("/openai/llm/v1/chat/unauthorized", AiConfig.AiProxy(AiConfig.Plugin(Chat, Auth("Bearer wrong-key", false), AiConfig.Model("gpt-3.5-turbo", chatGood)))),
            AiConfig.Route("/openai/llm/v1/chat/bad_request", AiConfig.AiProxy(AiConfig.Plugin(Chat, AiConfig.HeaderAuth, AiConfig.Model("gpt-3.5-turbo", upstream.Url("/llm/v1/chat/bad_request"))))),
            AiConfig.Route("/openai/llm/v1/completions/bad_request", AiConfig.AiProxy(AiConfig.Plugin(Completions, AiConfig.HeaderAuth, AiConfig.Model("gpt-3.5-turbo-instruct", upstream.Url("/llm/v1/completions/bad_request"))))),
            AiConfig.Route("/openai/llm/v1/chat/internal_server_error", AiConfig.AiProxy(AiConfig.Plugin(Chat, AiConfig.HeaderAuth, AiConfig.Model("gpt-3.5-turbo", upstream.Url("/llm/v1/chat/internal_server_error"))))));
    }

    private static string Auth(string value, bool allowOverride) =>
        $$"""{"header_name":"Authorization","header_value":"{{value}}","allow_override":{{(allowOverride ? "true" : "false")}}}""";

    private static string Param(string location, bool allowOverride) =>
        $$"""{"param_name":"apikey","param_value":"openai-key","param_location":"{{location}}","allow_override":{{(allowOverride ? "true" : "false")}}}""";
}
