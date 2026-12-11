using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Core.Lua;
using WoodRun.Llm.Requests;
using WoodRun.Llm.Schemas;

namespace WoodRun.Llm.Drivers.Ollama;

public static class OllamaFormat
{
    public const string PromptAndMessages = "cannot run raw 'prompt' and chat history 'messages' requests at the same time - refer to schema";

    private const string JsonContentType = "application/json";
    private const string DecodeFailed = "failed to decode ollama response";

    public static LlmResult<LlmProviderRequest> ToOllama(JsonObject request, LlmModelConfig model)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(model);
        if (LuaJson.IsTruthy(request, "prompt") && LuaJson.IsTruthy(request, "messages"))
        {
            return LlmResults.Fail<LlmProviderRequest>(PromptAndMessages);
        }

        var input = new JsonObject();
        if (LuaJson.IsTruthy(request, "messages"))
        {
            input["messages"] = request["messages"]?.DeepClone();
        }
        else if (LuaJson.IsTruthy(request, "prompt"))
        {
            input["prompt"] = request["prompt"]?.DeepClone();
        }

        input["stream"] = LuaJson.IsTruthy(request, "stream") ? request["stream"]?.DeepClone() : false;
        CopyWhenPresent(input, "model", model.Name is { } name ? JsonValue.Create(name) : request["name"]);
        CopyWhenPresent(input, "tools", request["tools"]);
        CopyWhenPresent(input, "tool_choice", request["tool_choice"]);
        if (model.Options is not null)
        {
            var options = new JsonObject();
            CopyWhenPresent(options, "num_predict", request["max_tokens"]);
            CopyWhenPresent(options, "temperature", request["temperature"]);
            CopyWhenPresent(options, "top_p", request["top_p"]);
            CopyWhenPresent(options, "top_k", request["top_k"]);
            input["options"] = options;
        }

        return LlmResults.Ok(new LlmProviderRequest(input, JsonContentType));
    }

    public static LlmResult<string> FromOllama(string response, LlmModelConfig model, string routeType)
    {
        ArgumentNullException.ThrowIfNull(model);
        if (Parse(response) is not JsonObject table)
        {
            return LlmResults.Fail<string>(DecodeFailed);
        }

        var output = OllamaResponses.Build(table, model, routeType);
        return output is null
            ? LlmResults.Fail<string>("no ollama-format transformer for response type " + routeType)
            : LlmResults.Ok(CjsonText.Encode(output));
    }

    public static LlmStreamFrame FromOllamaStream(Streaming.SseEvent streamEvent, string routeType)
    {
        ArgumentNullException.ThrowIfNull(streamEvent);
        if (Parse(streamEvent.Data) is not JsonObject table)
        {
            return new LlmStreamFrame(null, DecodeFailed);
        }

        return OllamaResponses.StreamFrame(table, routeType);
    }

    internal static JsonNode? Parse(string? text)
    {
        if (text is null)
        {
            return null;
        }

        try
        {
            return JsonNode.Parse(text);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    internal static void CopyWhenPresent(JsonObject target, string key, JsonNode? value)
    {
        if (value is not null)
        {
            target[key] = value.DeepClone();
        }
    }
}
