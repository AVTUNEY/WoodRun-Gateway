using System.Text.Json.Nodes;
using WoodRun.Core.Lua;
using WoodRun.Llm.Analytics;
using WoodRun.Llm.Requests;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Streaming;

namespace WoodRun.Llm.Drivers.Bedrock;

internal static class BedrockStreamEvents
{
    private const string ChunkObject = "chat.completion.chunk";

    private static readonly LlmStreamFrame _empty = new("");

    public static LlmStreamFrame Convert(SseEvent streamEvent, LlmModelConfig model)
    {
        if (streamEvent.Data is not { } data || LuaTables.Decode(data).Value is not { } message)
        {
            return _empty;
        }

        var eventType = LuaTables.Get(LuaTables.Get(message, "headers"), ":event-type");
        if (eventType is null || LuaTables.Decode(LuaTables.Get(message, "body")).Value is not { } body)
        {
            return _empty;
        }

        return LuaJson.AsString(eventType) switch
        {
            "messageStart" => Encode(Chunk(model, MessageStart(body), systemFingerprint: true)),
            "contentBlockStart" when LuaTables.IsTruthy(LuaTables.Get(body, "start"), "toolUse") => Encode(Chunk(model, ToolStart(body), systemFingerprint: true)),
            "contentBlockDelta" => Encode(Chunk(model, Delta(body), systemFingerprint: true)),
            "messageStop" => Encode(Chunk(model, Stop(body), systemFingerprint: false)),
            "metadata" => new LlmStreamFrame(LlmStreamContentTypes.SseTerminator, Usage: Usage(body)),
            _ => default,
        };
    }

    private static LlmStreamFrame Encode(JsonObject chunk) => new(CjsonText.Encode(chunk));

    private static JsonObject Chunk(LlmModelConfig model, JsonObject choice, bool systemFingerprint)
    {
        var chunk = new JsonObject { ["choices"] = new JsonArray(choice) };
        if (model.Name is { } name)
        {
            chunk["model"] = name;
        }

        chunk["object"] = ChunkObject;
        if (systemFingerprint)
        {
            chunk["system_fingerprint"] = null;
        }

        return chunk;
    }

    private static JsonObject Choice(JsonObject delta) => new() { ["delta"] = delta, ["index"] = 0, ["logprobs"] = null };

    private static JsonObject MessageStart(JsonNode body)
    {
        var delta = new JsonObject { ["content"] = "" };
        LuaTables.Copy(delta, "role", body, "role");
        return Choice(delta);
    }

    private static JsonObject ToolStart(JsonNode body)
    {
        var toolUse = LuaTables.Get(LuaTables.Get(body, "start"), "toolUse");
        var call = new JsonObject();
        LuaTables.Copy(call, "index", body, "contentBlockIndex");
        LuaTables.Copy(call, "id", toolUse, "toolUseId");
        var function = new JsonObject();
        LuaTables.Copy(function, "name", toolUse, "name");
        function["arguments"] = "";
        call["function"] = function;
        return Choice(new JsonObject { ["tool_calls"] = new JsonArray(call) });
    }

    private static JsonObject Delta(JsonNode body)
    {
        var delta = LuaTables.Get(body, "delta");
        if (!LuaTables.IsTruthy(delta, "toolUse"))
        {
            var text = LuaTables.IsTruthy(delta, "text") ? LuaTables.Get(delta, "text")?.DeepClone() : "";
            return Choice(new JsonObject { ["content"] = text });
        }

        var call = new JsonObject();
        LuaTables.Copy(call, "index", body, "contentBlockIndex");
        var function = new JsonObject();
        LuaTables.Copy(function, "arguments", LuaTables.Get(delta, "toolUse"), "input");
        call["function"] = function;
        return Choice(new JsonObject { ["tool_calls"] = new JsonArray(call) });
    }

    private static JsonObject Stop(JsonNode body)
    {
        return new JsonObject
        {
            ["delta"] = new JsonObject(),
            ["index"] = 0,
            ["finish_reason"] = BedrockStopReasons.ToOpenAi(LuaTables.Get(body, "stopReason")),
            ["logprobs"] = null,
        };
    }

    private static LlmTokenUsage Usage(JsonNode body)
    {
        var usage = LuaTables.Get(body, "usage");
        return new LlmTokenUsage(LuaJson.AsNumber(LuaTables.Get(usage, "inputTokens")) ?? 0, LuaJson.AsNumber(LuaTables.Get(usage, "outputTokens")) ?? 0);
    }
}
