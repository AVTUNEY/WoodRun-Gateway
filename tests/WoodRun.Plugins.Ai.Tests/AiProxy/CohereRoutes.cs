using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

internal static class CohereRoutes
{
    private const string Chat = "llm/v1/chat";
    private const string Completions = "llm/v1/completions";

    public static string Config(FakeAnthropicCohere upstream)
    {
        var chatGood = upstream.Url("/llm/v1/chat/good");
        return AiConfig.Declarative(
            Route("/cohere/llm/v1/chat/good", Chat, Auth("Bearer cohere-key", true), chatGood),
            Route("/cohere/llm/v1/chat/good-no-allow-override", Chat, Auth("Bearer cohere-key", false), chatGood),
            Route("/cohere/llm/v1/chat/bad_upstream_response", Chat, Auth("Bearer cohere-key", null), upstream.Url("/llm/v1/chat/bad_upstream_response")),
            Route("/cohere/llm/v1/completions/good", Completions, Auth("Bearer cohere-key", null), upstream.Url("/llm/v1/completions/good")),
            Route("/cohere/llm/v1/chat/unauthorized", Chat, Auth("Bearer wrong-key", null), chatGood),
            Route("/cohere/llm/v1/chat/bad_request", Chat, Auth("Bearer cohere-key", null), upstream.Url("/llm/v1/chat/bad_request")),
            Route("/cohere/llm/v1/completions/bad_request", Completions, Auth("Bearer cohere-key", null), upstream.Url("/llm/v1/completions/bad_request")),
            Route("/cohere/llm/v1/chat/internal_server_error", Chat, Auth("Bearer cohere-key", null), upstream.Url("/llm/v1/chat/internal_server_error")));
    }

    public static string StreamingConfig(FakeAnthropicCohere upstream) => AiConfig.Declarative(
        AiConfig.Route(
            "/cohere/llm/v1/chat/good",
            AiConfig.AiProxy(AiConfig.Plugin(Chat, Auth("Bearer cohere-key", null), Model(upstream.Url("/cohere/llm/v1/chat/good"), costs: true)))));

    private static string Model(string upstreamUrl, bool costs = false)
    {
        var costFields = costs ? ",\"input_cost\":10.0,\"output_cost\":10.0" : "";
        return string.Concat("{\"name\":\"command\",\"provider\":\"cohere\",\"options\":{\"max_tokens\":256,\"temperature\":1.0,\"upstream_url\":\"", upstreamUrl, "\"", costFields, "}}");
    }

    private static string Route(string path, string routeType, string auth, string upstreamUrl) =>
        AiConfig.Route(path, AiConfig.AiProxy(AiConfig.Plugin(routeType, auth, Model(upstreamUrl))));

    private static string Auth(string value, bool? allowOverride)
    {
        var allow = allowOverride is { } flag ? (flag ? ",\"allow_override\":true" : ",\"allow_override\":false") : "";
        return string.Concat("{\"header_name\":\"Authorization\",\"header_value\":\"", value, "\"", allow, "}");
    }
}
