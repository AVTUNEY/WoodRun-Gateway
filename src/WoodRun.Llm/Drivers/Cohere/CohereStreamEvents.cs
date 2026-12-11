using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Core.Lua;
using WoodRun.Llm.Analytics;
using WoodRun.Llm.Requests;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Streaming;

namespace WoodRun.Llm.Drivers.Cohere;

internal static class CohereStreamEvents
{
    private const string DecodeFailed = "failed to decode event frame from cohere: ";
    private const string MissingTokenCount = "attempt to index field 'token_count' (a nil value)";
    private const string ChunkObject = "chat.completion.chunk";
    private const string ResponseKey = "response";
    private const string TokenCountKey = "token_count";

    public static LlmStreamFrame Translate(SseEvent streamEvent, LlmModelConfig model, string routeType, LlmStreamState state)
    {
        if (string.IsNullOrEmpty(streamEvent.Data))
        {
            return new LlmStreamFrame(null);
        }

        JsonObject data;
        try
        {
            data = JsonNode.Parse(streamEvent.Data) as JsonObject ?? [];
        }
        catch (JsonException exception)
        {
            return new LlmStreamFrame(null, DecodeFailed + exception.Message);
        }

        return LuaJson.AsString(data["event_type"]) switch
        {
            "stream-start" => Start(data, model, state),
            "text-generation" => new LlmStreamFrame(Token(data, model, routeType, state)),
            "stream-end" => End(data),
            _ => new LlmStreamFrame(null),
        };
    }

    private static LlmStreamFrame Start(JsonObject data, LlmModelConfig model, LlmStreamState state)
    {
        state.StreamId = LuaJson.AsString(data["generation_id"]);
        var choice = new JsonObject { ["delta"] = new JsonObject { ["content"] = "", ["role"] = "assistant" }, ["index"] = 0 };
        var chunk = new JsonObject { ["choices"] = new JsonArray(choice) };
        LlmLuaFields.Copy(chunk, "id", data, "generation_id");
        return new LlmStreamFrame(Encode(chunk, model, ChunkObject));
    }

    private static string? Token(JsonObject data, LlmModelConfig model, string routeType, LlmStreamState state)
    {
        var text = LuaJson.IsTruthy(data, "text") ? data["text"]?.DeepClone() : "";
        var choice = routeType == LlmRouteTypes.Chat
            ? new JsonObject { ["delta"] = new JsonObject { ["content"] = text } }
            : new JsonObject { ["text"] = text };
        choice["index"] = 0;
        choice["finish_reason"] = null;
        choice["logprobs"] = null;
        var chunk = new JsonObject { ["choices"] = new JsonArray(choice) };
        if (state.StreamId is { } id)
        {
            chunk["id"] = id;
        }

        return Encode(chunk, model, routeType == LlmRouteTypes.Chat ? ChunkObject : "text_completion");
    }

    private static LlmStreamFrame End(JsonObject data)
    {
        var response = data[ResponseKey] as JsonObject;
        var billed = (response?["meta"] as JsonObject)?["billed_units"] as JsonObject;
        var completion = Tokens(billed, "output_tokens") ?? Tokens(response?[TokenCountKey] as JsonObject, "response_tokens");
        var prompt = Tokens(billed, "input_tokens");
        if (prompt is null && LuaJson.IsTruthy(response, TokenCountKey))
        {
            if (data[TokenCountKey] is not JsonObject eventTokenCount)
            {
                return new LlmStreamFrame(null, MissingTokenCount);
            }

            prompt = Tokens(eventTokenCount, "prompt_tokens");
        }

        return new LlmStreamFrame(LlmStreamContentTypes.SseTerminator, null, new LlmTokenUsage(prompt ?? 0, completion ?? 0));
    }

    private static double? Tokens(JsonObject? source, string key) =>
        LuaJson.IsTruthy(source, key) ? LuaJson.AsNumber(source![key]) : null;

    private static string Encode(JsonObject chunk, LlmModelConfig model, string objectName)
    {
        if (model.Name is { } name)
        {
            chunk["model"] = name;
        }

        chunk["object"] = objectName;
        return CjsonText.Encode(chunk);
    }
}
