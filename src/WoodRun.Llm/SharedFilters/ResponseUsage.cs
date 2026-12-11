using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Llm.Analytics;
using WoodRun.Llm.Requests;

namespace WoodRun.Llm.SharedFilters;

internal static class ResponseUsage
{
    public static JsonNode? TryParse(ReadOnlySpan<byte> body, out string? error)
    {
        try
        {
            error = null;
            return JsonNode.Parse(body);
        }
        catch (JsonException exception)
        {
            error = exception.Message;
            return null;
        }
    }

    public static void Record(AiMetrics metrics, JsonNode? response)
    {
        var usage = (response as JsonObject)?["usage"] as JsonObject;
        if (LuaJson.AsNumber(usage?["prompt_tokens"]) is { } prompt)
        {
            metrics.Set(AiMetric.PromptTokens, prompt);
        }

        if (LuaJson.AsNumber(usage?["completion_tokens"]) is { } completion)
        {
            metrics.Set(AiMetric.CompletionTokens, completion);
        }
    }
}
