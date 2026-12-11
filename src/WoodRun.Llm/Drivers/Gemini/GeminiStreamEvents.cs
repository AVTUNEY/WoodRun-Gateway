using System.Text.Json.Nodes;
using WoodRun.Core.Lua;
using WoodRun.Llm.Analytics;
using WoodRun.Llm.Requests;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Streaming;

namespace WoodRun.Llm.Drivers.Gemini;

internal static class GeminiStreamEvents
{
    private const string DecodeFailed = "failed to decode stream event frame from gemini";

    public static LlmStreamFrame Convert(SseEvent streamEvent, LlmModelConfig model)
    {
        if (streamEvent.Data is not { Length: > 0 } data)
        {
            return default;
        }

        if (data == LlmStreamContentTypes.SseTerminator)
        {
            return new LlmStreamFrame(LlmStreamContentTypes.SseTerminator);
        }

        var decoded = LuaTables.Decode(data);
        if (!decoded.IsSuccess)
        {
            return new LlmStreamFrame(null, DecodeFailed);
        }

        var parsed = decoded.Value;
        var delta = GeminiCandidates.IsResponseContent(parsed)
            ? new JsonObject { ["content"] = GeminiCandidates.Parts(parsed)[0]!["text"]?.DeepClone(), ["role"] = "assistant" }
            : GeminiCandidates.IsToolContent(parsed) ? new JsonObject { ["tool_calls"] = GeminiCandidates.ToolCalls(parsed, withType: true) }
            : null;
        return delta is null ? default : new LlmStreamFrame(CjsonText.Encode(Chunk(parsed, delta, model)), Usage: Usage(parsed));
    }

    private static JsonObject Chunk(JsonNode? parsed, JsonObject delta, LlmModelConfig model)
    {
        var choice = new JsonObject { ["delta"] = delta, ["index"] = 0 };
        LuaTables.CopyTruthy(choice, "finish_reason", GeminiCandidates.First(parsed), "finishReason");
        var chunk = new JsonObject();
        if (model.Name is { } name)
        {
            chunk["model"] = name;
        }

        chunk["choices"] = new JsonArray(choice);
        return chunk;
    }

    private static LlmTokenUsage Usage(JsonNode? parsed)
    {
        var usage = LuaTables.Get(parsed, "usageMetadata");
        return new LlmTokenUsage(LuaJson.AsNumber(LuaTables.Get(usage, "promptTokenCount")) ?? 0, LuaJson.AsNumber(LuaTables.Get(usage, "candidatesTokenCount")) ?? 0);
    }
}
