using System.Text.Json.Nodes;
using WoodRun.Llm.Schemas;

namespace WoodRun.Llm.Drivers.Gemini;

internal static class GeminiRequests
{
    private const string LegacyModelPrefix = "gemini-1.0";
    private const string LegacySystemPrompt = "system prompts aren't supported on gemini-1.0 models";

    public static LlmResult<JsonObject> ToGemini(JsonObject request, string? modelName)
    {
        var gemini = new JsonObject();
        if (request["messages"] is JsonArray { Count: > 0 } messages)
        {
            var error = ConvertMessages(gemini, messages, modelName);
            if (error is not null)
            {
                return LlmResults.Fail<JsonObject>(error);
            }
        }

        gemini["generationConfig"] = GenerationConfig(request);
        if (LuaTables.IsTruthy(request, "tools") && GeminiTools.ToGemini(request["tools"]) is { } tools)
        {
            gemini["tools"] = tools;
        }

        LuaTables.Copy(gemini, "tool_config", request, "tool_config");
        return LlmResults.Ok(gemini);
    }

    private static string? ConvertMessages(JsonObject gemini, JsonArray messages, string? modelName)
    {
        var converter = new GeminiMessages();
        for (var index = 0; index < messages.Count; index++)
        {
            if (converter.Add(messages[index], index + 1) is { } error)
            {
                return error;
            }
        }

        if (converter.Contents is { } contents)
        {
            gemini["contents"] = contents;
        }

        if (converter.SystemPrompt is not { } system)
        {
            return null;
        }

        if (modelName is not null && modelName.StartsWith(LegacyModelPrefix, StringComparison.Ordinal))
        {
            return LegacySystemPrompt;
        }

        gemini["systemInstruction"] = new JsonObject { ["parts"] = new JsonArray(new JsonObject { ["text"] = system.ToString() }) };
        return null;
    }

    private static JsonObject GenerationConfig(JsonObject request)
    {
        var config = new JsonObject();
        LuaTables.Copy(config, "maxOutputTokens", request, "max_tokens");
        LuaTables.Copy(config, "stopSequences", request, "stop");
        LuaTables.Copy(config, "temperature", request, "temperature");
        LuaTables.Copy(config, "topK", request, "top_k");
        LuaTables.Copy(config, "topP", request, "top_p");
        return config;
    }
}
