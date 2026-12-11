using System.Text.Json.Nodes;
using WoodRun.Core.Lua;
using WoodRun.Llm.Analytics;
using WoodRun.Llm.Requests;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Streaming;

namespace WoodRun.Llm.Drivers.Ollama;

internal static class OllamaResponses
{
    public static JsonObject? Build(JsonObject response, LlmModelConfig model, string routeType)
    {
        var evalCount = LuaJson.AsNumber(response["eval_count"]);
        var promptCount = LuaJson.AsNumber(response["prompt_eval_count"]);
        var stopReason = evalCount is { } count && count == (model.Options?.MaxTokens ?? -1) ? "length" : "stop";
        var output = new JsonObject();
        OllamaFormat.CopyWhenPresent(output, "model", response["model"]);
        OllamaFormat.CopyWhenPresent(output, "created", response["created_at"]);
        output["usage"] = new JsonObject
        {
            ["completion_tokens"] = evalCount ?? 0,
            ["prompt_tokens"] = promptCount ?? 0,
            ["total_tokens"] = (evalCount ?? 0) + (promptCount ?? 0),
        };
        switch (routeType)
        {
            case LlmRouteTypes.Chat:
                output["object"] = "chat.completion";
                output["choices"] = new JsonArray(Choice(response["finish_reason"] ?? JsonValue.Create(stopReason), "message", response["message"]));
                return output;
            case LlmRouteTypes.Completions:
                output["object"] = "text_completion";
                output["choices"] = new JsonArray(Choice(null, "text", response["response"]));
                return output;
            default:
                return null;
        }
    }

    public static LlmStreamFrame StreamFrame(JsonObject response, string routeType)
    {
        if (LuaJson.IsTruthy(response, "done"))
        {
            var usage = new LlmTokenUsage(LuaJson.AsNumber(response["prompt_eval_count"]) ?? 0, LuaJson.AsNumber(response["eval_count"]) ?? 0);
            return new LlmStreamFrame(LlmStreamContentTypes.SseTerminator, null, usage);
        }

        var choice = routeType == LlmRouteTypes.Chat
            ? new JsonObject { ["delta"] = new JsonObject { ["content"] = LuaJson.Path(response, "message", "content")?.DeepClone() ?? "" }, ["index"] = 0 }
            : new JsonObject { ["text"] = response["response"]?.DeepClone() ?? "", ["index"] = 0 };
        if (routeType is not (LlmRouteTypes.Chat or LlmRouteTypes.Completions))
        {
            return new LlmStreamFrame(null);
        }

        var chunk = new JsonObject { ["choices"] = new JsonArray(choice) };
        OllamaFormat.CopyWhenPresent(chunk, "model", response["model"]);
        chunk["object"] = routeType == LlmRouteTypes.Chat ? "chat.completion.chunk" : "text_completion";
        return new LlmStreamFrame(CjsonText.Encode(chunk));
    }

    private static JsonObject Choice(JsonNode? finishReason, string field, JsonNode? value)
    {
        var choice = new JsonObject();
        OllamaFormat.CopyWhenPresent(choice, "finish_reason", finishReason);
        choice["index"] = 0;
        OllamaFormat.CopyWhenPresent(choice, field, value);
        return choice;
    }
}
