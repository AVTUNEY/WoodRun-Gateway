using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

internal static class AzureRoutes
{
    public const string StatsPluginId = "0a4e5dfe-0a8a-4a52-9e27-5b4a5c1f0b4d";

    private const string Chat = "llm/v1/chat";
    private const string Completions = "llm/v1/completions";
    private const string LlmPreserve = "preserve";
    private const string Stats = """{"log_payloads":false,"log_statistics":true}""";
    private const string PathParamsRoute = """{"name":"azure-path-params","paths":["~/ai/openai/deployments/(?<azure_deployment>[^#?/]+)(?<operation_path>[^#?]+)$"],"protocols":["http","https"],"strip_path":true,"plugins":[{0}]}""";

    public static string Config(FakeOpenAi upstream, AiLogFile statsLog)
    {
        var chatGood = upstream.Url("/llm/v1/chat/good");
        return AiConfig.Declarative(
            AiConfig.Route("/azure/llm/v1/chat/good", AiConfig.AiProxy(AiConfig.Plugin(Chat, Auth("azure-key", true), Model("gpt-3.5-turbo", chatGood), Stats), StatsPluginId), AiConfig.FileLog(statsLog.Path)),
            AiConfig.Route("/azure/llm/v1/chat/good-no-allow-override", AiConfig.AiProxy(AiConfig.Plugin(Chat, Auth("azure-key", false), Model("gpt-3.5-turbo", chatGood)))),
            AiConfig.Route("/azure/llm/v1/chat/bad_upstream_response", AiConfig.AiProxy(AiConfig.Plugin(Chat, Auth("azure-key"), Model("gpt-3.5-turbo", upstream.Url("/llm/v1/chat/bad_upstream_response"))))),
            AiConfig.Route("/azure/llm/v1/completions/good", AiConfig.AiProxy(AiConfig.Plugin(Completions, Auth("azure-key"), Model("gpt-3.5-turbo-instruct", upstream.Url("/llm/v1/completions/good"))))),
            AiConfig.Route("/azure/llm/v1/chat/unauthorized", AiConfig.AiProxy(AiConfig.Plugin(Chat, Auth("wrong-key"), Model("gpt-3.5-turbo", chatGood)))),
            AiConfig.Route("/azure/llm/v1/chat/bad_request", AiConfig.AiProxy(AiConfig.Plugin(Chat, Auth("azure-key"), Model("gpt-3.5-turbo", upstream.Url("/llm/v1/chat/bad_request"))))),
            AiConfig.Route("/azure/llm/v1/completions/bad_request", AiConfig.AiProxy(AiConfig.Plugin(Completions, Auth("azure-key"), Model("gpt-3.5-turbo-instruct", upstream.Url("/llm/v1/completions/bad_request"))))),
            AiConfig.Route("/azure/llm/v1/chat/internal_server_error", AiConfig.AiProxy(AiConfig.Plugin(Chat, Auth("azure-key"), Model("gpt-3.5-turbo", upstream.Url("/llm/v1/chat/internal_server_error"))))),
            PathParamsRoute.Replace("{0}", AiConfig.AiProxy(AiConfig.Plugin(LlmPreserve, Auth("azure-key"), PathParamsModel(upstream))), StringComparison.Ordinal),
            AiConfig.Route("/override/path/completely", AiConfig.AiProxy(AiConfig.Plugin(LlmPreserve, Auth("azure-key"), Model("gpt-3.5-turbo", upstream.Url("/ignored/by/preserve"))))),
            AiConfig.Route("/override/path/incorrectly", AiConfig.AiProxy(AiConfig.Plugin(LlmPreserve, Auth("azure-key"), Model("gpt-3.5-turbo", upstream.Url("/ignored/by/preserve"))))));
    }

    private static string Auth(string key, bool? allowOverride = null) => allowOverride is { } allow
        ? $$"""{"header_name":"api-key","header_value":"{{key}}","allow_override":{{(allow ? "true" : "false")}}}"""
        : $$"""{"header_name":"api-key","header_value":"{{key}}"}""";

    private static string Model(string name, string upstreamUrl) =>
        $$$"""{"name":"{{{name}}}","provider":"azure","options":{"max_tokens":256,"temperature":1.0,"upstream_url":"{{{upstreamUrl}}}","azure_instance":"001-woodrun-t","azure_deployment_id":"gpt-3.5-custom"}}""";

    private static string PathParamsModel(FakeOpenAi upstream) =>
        $$$"""{"name":"gpt-3.5-turbo","provider":"azure","options":{"max_tokens":256,"temperature":1.0,"azure_instance":"001-woodrun-t","upstream_url":"{{{upstream.Url("/openai/deployments/$(uri_captures.azure_deployment)/other/operation")}}}","upstream_path":"$(uri_captures.operation_path)","azure_deployment_id":"$(uri_captures.azure_deployment)"}}""";
}
