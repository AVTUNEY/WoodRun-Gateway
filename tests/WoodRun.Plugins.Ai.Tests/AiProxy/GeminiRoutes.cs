using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

internal static class GeminiRoutes
{
    public const string StatsPluginId = "17434c15-2c7c-4c2f-b87a-58880533a3c1";

    private const string Auth = """{"header_name":"Authorization","header_value":"Bearer gemini-key"}""";
    private const string Everything = """{"log_payloads":true,"log_statistics":true}""";

    public static string Config(FakeGemini upstream, AiLogFile payloadsLog)
    {
        var url = upstream.Url(FakeGemini.ChatPath);
        var good = AiConfig.AiProxy(Plugin($$$"""{"name":"gemini-1.5-pro","provider":"gemini","options":{"max_tokens":256,"temperature":1.0,"upstream_url":"{{{url}}}","input_cost":15.0,"output_cost":15.0}}"""), StatsPluginId);
        var fromVariable = AiConfig.AiProxy(Plugin($$$"""{"name":"$(uri_captures.model)","provider":"gemini","options":{"upstream_url":"{{{url}}}"}}"""));
        var variableRoute = $$$"""{"name":"gemini-chat-good-with-var","paths":["~/gemini/llm/v1/chat/good/(?<model>[^/]+)"],"protocols":["http"],"strip_path":true,"plugins":[{{{fromVariable}}}]}""";
        return AiConfig.Declarative(AiConfig.Route("/gemini/llm/v1/chat/good", good, AiConfig.FileLog(payloadsLog.Path)), variableRoute);
    }

    private static string Plugin(string model) =>
        string.Concat("{\"route_type\":\"llm/v1/chat\",\"auth\":", Auth, ",\"logging\":", Everything, ",\"model\":", model, "}");
}
