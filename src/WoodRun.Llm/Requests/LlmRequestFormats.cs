using System.Text.Json.Nodes;
using WoodRun.Llm.Schemas;

namespace WoodRun.Llm.Requests;

public static class LlmRequestFormats
{
    private const string MultipleFormats = "request matches multiple LLM request formats";
    private const string UnknownFormat = "request format not recognised";

    public static string? CheckCompatible(JsonObject request, string routeType)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (routeType == LlmRouteTypes.Preserve)
        {
            return null;
        }

        var isChat = LuaJson.IsNonEmptyArray(request["messages"]);
        var isCompletion = LuaJson.AsString(request["prompt"]) is not null;
        if (isChat && isCompletion)
        {
            return MultipleFormats;
        }

        var format = isChat ? LlmRouteTypes.Chat : isCompletion ? LlmRouteTypes.Completions : null;
        if (format is null)
        {
            return UnknownFormat;
        }

        return format == routeType
            ? null
            : string.Concat("[", format, "] message format is not compatible with [", routeType, "] route type");
    }

    public static bool IsValidPrompt(JsonObject? request) =>
        request is not null && (LuaJson.IsNonEmptyArray(request["messages"]) || LuaJson.AsString(request["prompt"]) is not null);
}
