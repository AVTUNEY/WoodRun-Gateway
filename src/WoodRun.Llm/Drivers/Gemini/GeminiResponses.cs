using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Core.Lua;
using WoodRun.Llm.Schemas;

namespace WoodRun.Llm.Drivers.Gemini;

internal static class GeminiResponses
{
    public const string RequestTransformerFilter = "ai-request-transformer-transform-request";
    public const string ResponseTransformerFilter = "ai-response-transformer-transform-response";

    private const string DecodeFailed = "failed to decode response from Gemini";
    private const string NoCandidates = "no generation candidates received from Gemini, or max_tokens too short";
    private const string SafetyBreach = "transformation generation candidate breached Gemini content safety";
    private const string MissingFinishReason = "bad argument #1 to 'lower' (string expected, got nil)";

    public static LlmResult<string> FromGemini(string response, LlmModelConfig model, IReadOnlySet<string> executedFilters)
    {
        var decoded = LuaTables.Decode(response);
        if (!decoded.IsSuccess)
        {
            return LlmResults.Fail<string>(DecodeFailed);
        }

        var parsed = decoded.Value;
        if (GeminiCandidates.First(parsed) is null)
        {
            return LlmResults.Fail<string>(NoCandidates);
        }

        if (GeminiCandidates.IsSafetyFailure(parsed) && (executedFilters.Contains(RequestTransformerFilter) || executedFilters.Contains(ResponseTransformerFilter)))
        {
            return LlmResults.Fail<string>(SafetyBreach);
        }

        var messages = new JsonObject();
        var choice = Choice(parsed);
        if (!choice.IsSuccess)
        {
            return LlmResults.Fail<string>(choice.Error!);
        }

        messages["choices"] = choice.Value is { } first ? new JsonArray(first) : new JsonObject();
        if (model.Name is { } name)
        {
            messages["model"] = name;
        }

        if (GeminiCandidates.IsResponseContent(parsed))
        {
            messages["object"] = "chat.completion";
        }

        if (LuaTables.Get(parsed, "usageMetadata") is JsonObject usage)
        {
            messages["usage"] = Usage(usage);
        }

        return LlmResults.Ok(CjsonText.Encode(messages));
    }

    private static LlmResult<JsonObject?> Choice(JsonNode? parsed)
    {
        if (GeminiCandidates.IsResponseContent(parsed))
        {
            if (FinishReason(LuaTables.Get(GeminiCandidates.First(parsed), "finishReason")) is not { } finishReason)
            {
                return LlmResults.Fail<JsonObject?>(MissingFinishReason);
            }

            var message = new JsonObject { ["role"] = "assistant", ["content"] = GeminiCandidates.Parts(parsed)[0]!["text"]?.DeepClone() };
            return LlmResults.Ok<JsonObject?>(new JsonObject { ["index"] = 0, ["message"] = message, ["finish_reason"] = finishReason });
        }

        if (GeminiCandidates.IsToolContent(parsed))
        {
            var message = new JsonObject { ["role"] = "assistant", ["tool_calls"] = GeminiCandidates.ToolCalls(parsed, withType: false) };
            return LlmResults.Ok<JsonObject?>(new JsonObject { ["index"] = 0, ["message"] = message });
        }

        return LlmResults.Ok<JsonObject?>(null);
    }

    private static string? FinishReason(JsonNode? finishReason) => finishReason switch
    {
        JsonValue text when text.GetValueKind() == JsonValueKind.String => text.GetValue<string>().ToLowerInvariant(),
        JsonValue number when number.GetValueKind() == JsonValueKind.Number => number.GetValue<double>().ToString(CultureInfo.InvariantCulture),
        _ => null,
    };

    private static JsonObject Usage(JsonObject usage)
    {
        var converted = new JsonObject();
        LuaTables.Copy(converted, "prompt_tokens", usage, "promptTokenCount");
        LuaTables.Copy(converted, "completion_tokens", usage, "candidatesTokenCount");
        LuaTables.Copy(converted, "total_tokens", usage, "totalTokenCount");
        return converted;
    }
}
