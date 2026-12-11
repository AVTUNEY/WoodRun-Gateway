using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

internal static class AnthropicRoutes
{
    private const string Chat = "llm/v1/chat";
    private const string Completions = "llm/v1/completions";

    public static string Config(FakeAnthropicCohere upstream)
    {
        var chatGood = upstream.Url("/llm/v1/chat/good");
        return AiConfig.Declarative(
            Route("/anthropic/llm/v1/chat/good", Chat, Auth("anthropic-key", true), chatGood),
            Route("/anthropic/llm/v1/chat/good-no-allow-override", Chat, Auth("anthropic-key", false), chatGood),
            Route("/anthropic/llm/v1/chat/bad_upstream_response", Chat, Auth("anthropic-key", null), upstream.Url("/llm/v1/chat/bad_upstream_response")),
            Route("/anthropic/llm/v1/chat/no_usage_upstream_response", Chat, Auth("anthropic-key", null), upstream.Url("/llm/v1/chat/no_usage_upstream_response")),
            Route("/anthropic/llm/v1/chat/malformed_usage_upstream_response", Chat, Auth("anthropic-key", null), upstream.Url("/llm/v1/chat/malformed_usage_upstream_response")),
            Route("/anthropic/llm/v1/completions/good", Completions, Auth("anthropic-key", null), upstream.Url("/llm/v1/completions/good")),
            Route("/anthropic/llm/v1/chat/tool_choice", Chat, Auth("anthropic-key", null), upstream.Url("/llm/v1/chat/tool_choice")),
            Route("/anthropic/llm/v1/chat/unauthorized", Chat, Auth("wrong-key", null), chatGood),
            Route("/anthropic/llm/v1/chat/bad_request", Chat, Auth("anthropic-key", null), upstream.Url("/llm/v1/chat/bad_request")),
            Route("/anthropic/llm/v1/completions/bad_request", Completions, Auth("anthropic-key", null), upstream.Url("/llm/v1/completions/bad_request")),
            Route("/anthropic/llm/v1/chat/internal_server_error", Chat, Auth("anthropic-key", null), upstream.Url("/llm/v1/chat/internal_server_error")));
    }

    public static string StreamingConfig(FakeAnthropicCohere upstream) => AiConfig.Declarative(
        AiConfig.Route(
            "/anthropic/llm/v1/chat/good",
            AiConfig.AiProxy(AiConfig.Plugin(Chat, """{"header_name":"api-key","header_value":"anthropic-key"}""", Model(upstream.Url("/anthropic/llm/v1/chat/good"), costs: true)))));

    public static string Model(string upstreamUrl, bool costs = false)
    {
        var costFields = costs ? ",\"input_cost\":10.0,\"output_cost\":10.0" : "";
        return string.Concat("{\"name\":\"claude-2.1\",\"provider\":\"anthropic\",\"options\":{\"max_tokens\":256,\"temperature\":1.0,\"upstream_url\":\"", upstreamUrl, "\",\"anthropic_version\":\"2023-06-01\"", costFields, "}}");
    }

    private static string Route(string path, string routeType, string auth, string upstreamUrl) =>
        AiConfig.Route(path, AiConfig.AiProxy(AiConfig.Plugin(routeType, auth, Model(upstreamUrl))));

    private static string Auth(string value, bool? allowOverride)
    {
        var allow = allowOverride is { } flag ? (flag ? ",\"allow_override\":true" : ",\"allow_override\":false") : "";
        return string.Concat("{\"header_name\":\"x-api-key\",\"header_value\":\"", value, "\"", allow, "}");
    }
}
