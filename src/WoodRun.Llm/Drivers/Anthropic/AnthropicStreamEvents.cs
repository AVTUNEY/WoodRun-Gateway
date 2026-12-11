using System.Text.Json.Nodes;
using WoodRun.Core.Lua;
using WoodRun.Llm.Analytics;
using WoodRun.Llm.Requests;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Streaming;

namespace WoodRun.Llm.Drivers.Anthropic;

internal static class AnthropicStreamEvents
{
    public const string EmptyEvent = "transformation to stream event failed or empty stream event received";
    public const string MissingStartMetadata = "message_start is missing the metadata block";
    public const string MissingDeltaMetadata = "message_delta is missing the metadata block";

    private const string ChunkObject = "chat.completion.chunk";
    private const string UsageKey = "usage";

    public static LlmStreamFrame Translate(SseEvent streamEvent, LlmModelConfig model, LlmStreamState state)
    {
        var data = LlmLuaFields.Decode(streamEvent.Data);
        if (streamEvent.Event is not { } eventName || data is null)
        {
            return new LlmStreamFrame(null, EmptyEvent);
        }

        return eventName switch
        {
            "message_start" => LuaJson.IsTruthy(data, "message") ? Start(data, model, state) : new LlmStreamFrame(null, MissingStartMetadata),
            "message_delta" => LuaJson.IsTruthy(data, UsageKey) ? DeltaUsage(data) : new LlmStreamFrame(null, MissingDeltaMetadata),
            "content_block_start" or "content_block_delta" => new LlmStreamFrame(Delta(data, model, state)),
            "message_stop" => new LlmStreamFrame(LlmStreamContentTypes.SseTerminator),
            _ => new LlmStreamFrame(null),
        };
    }

    private static LlmStreamFrame Start(JsonObject data, LlmModelConfig model, LlmStreamState state)
    {
        var message = data["message"] as JsonObject ?? [];
        var usage = message[UsageKey] as JsonObject;
        var delta = new JsonObject { ["content"] = "" };
        LlmLuaFields.Copy(delta, "role", message, "role");
        var choice = new JsonObject { ["delta"] = delta, ["index"] = 0, ["logprobs"] = null };
        var chunk = new JsonObject { ["choices"] = new JsonArray(choice) };
        LlmLuaFields.Copy(chunk, "id", message, "id");
        SetModel(chunk, model);
        chunk["object"] = ChunkObject;
        chunk["system_fingerprint"] = null;
        state.StreamId = LuaJson.AsString(message["id"]);
        var tokens = new LlmTokenUsage(LuaJson.AsNumber(usage?["input_tokens"]), LuaJson.AsNumber(usage?["output_tokens"]));
        return new LlmStreamFrame(CjsonText.Encode(chunk), null, tokens);
    }

    private static LlmStreamFrame DeltaUsage(JsonObject data)
    {
        var usage = data[UsageKey] as JsonObject;
        return new LlmStreamFrame(null, null, new LlmTokenUsage(null, LuaJson.AsNumber(usage?["output_tokens"])));
    }

    private static string Delta(JsonObject data, LlmModelConfig model, LlmStreamState state)
    {
        var text = data["delta"] is JsonObject delta && LuaJson.IsTruthy(delta, "text") ? delta["text"]?.DeepClone() : "";
        var choice = new JsonObject
        {
            ["delta"] = new JsonObject { ["content"] = text },
            ["index"] = 0,
            ["finish_reason"] = null,
            ["logprobs"] = null,
        };
        var chunk = new JsonObject { ["choices"] = new JsonArray(choice) };
        if (state.StreamId is { } id)
        {
            chunk["id"] = id;
        }

        SetModel(chunk, model);
        chunk["object"] = ChunkObject;
        return CjsonText.Encode(chunk);
    }

    private static void SetModel(JsonObject chunk, LlmModelConfig model)
    {
        if (model.Name is { } name)
        {
            chunk["model"] = name;
        }
    }
}
