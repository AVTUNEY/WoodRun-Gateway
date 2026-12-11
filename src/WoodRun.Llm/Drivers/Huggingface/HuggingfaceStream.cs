using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Core.Lua;
using WoodRun.Llm.Drivers.Ollama;
using WoodRun.Llm.Requests;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Streaming;

namespace WoodRun.Llm.Drivers.Huggingface;

internal static class HuggingfaceStream
{
    public const string DecodeFailed = "failed to decode stream event frame from Hugging Face";

    public static LlmStreamFrame FromEvent(SseEvent streamEvent, LlmModelConfig model, string routeType)
    {
        if (streamEvent.Data is not { Length: > 0 } data)
        {
            return new LlmStreamFrame(null);
        }

        var parsed = OllamaFormat.Parse(data);
        if (parsed is null)
        {
            return new LlmStreamFrame(null, DecodeFailed);
        }

        if (parsed is JsonValue scalar && LuaJson.AsString(scalar) is null)
        {
            return new LlmStreamFrame(null, HuggingfaceResponses.UnexpectedError);
        }

        var chunk = routeType == LlmRouteTypes.Chat ? ChatChunk(parsed, model) : CompletionChunk(parsed, model);
        return new LlmStreamFrame(CjsonText.Encode(chunk));
    }

    private static JsonObject ChatChunk(JsonNode parsed, LlmModelConfig model)
    {
        var content = TryWalk(parsed, "choices", out var choices) && TryWalk(choices, 0, out var first)
            && TryWalk(first, "delta", out var delta) && TryWalk(delta, "content", out var found)
            ? found?.DeepClone()
            : JsonValue.Create("");
        var chunk = new JsonObject
        {
            ["choices"] = new JsonArray(new JsonObject
            {
                ["delta"] = new JsonObject { ["content"] = content, ["role"] = "assistant" },
                ["index"] = 0,
            }),
        };
        if (parsed is JsonObject table && LuaJson.IsTruthy(table, "model"))
        {
            chunk["model"] = table["model"]?.DeepClone();
        }
        else
        {
            OllamaFormat.CopyWhenPresent(chunk, "model", ModelName(model));
        }

        chunk["object"] = "chat.completion.chunk";
        return chunk;
    }

    private static JsonObject CompletionChunk(JsonNode parsed, LlmModelConfig model)
    {
        var text = TryWalk(parsed, "token", out var token) && TryWalk(token, "text", out var found)
            ? found?.DeepClone()
            : JsonValue.Create("");
        var chunk = new JsonObject
        {
            ["choices"] = new JsonArray(new JsonObject { ["text"] = text, ["index"] = 0 }),
        };
        OllamaFormat.CopyWhenPresent(chunk, "model", ModelName(model));
        chunk["object"] = "text_completion";
        return chunk;
    }

    private static bool TryWalk(JsonNode? node, string key, out JsonNode? value)
    {
        value = null;
        return node is JsonObject table && table.TryGetPropertyValue(key, out value) && IsTruthy(value);
    }

    private static bool TryWalk(JsonNode? node, int index, out JsonNode? value)
    {
        value = node is JsonArray array && index < array.Count ? array[index] : null;
        return node is JsonArray items && index < items.Count && IsTruthy(value);
    }

    private static JsonValue? ModelName(LlmModelConfig model) => model.Name is { } name ? JsonValue.Create(name) : null;

    private static bool IsTruthy(JsonNode? value) => value is not JsonValue scalar || scalar.GetValueKind() != JsonValueKind.False;
}
