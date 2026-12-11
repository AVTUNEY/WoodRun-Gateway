using System.Text.Json.Nodes;
using WoodRun.Core.Lua;
using WoodRun.Llm.Drivers.Ollama;
using WoodRun.Llm.Requests;
using WoodRun.Llm.Schemas;

namespace WoodRun.Llm.Drivers.Huggingface;

internal static class HuggingfaceResponses
{
    public const string UnexpectedError = "unexpected_error";

    private const string DecodeFailed = "Failed to decode response";
    private const string InvalidFormat = "Invalid response format";
    private const string FinishReason = "complete";

    public static LlmResult<string> FromHuggingface(string response, LlmModelConfig model, string routeType)
    {
        var parsed = OllamaFormat.Parse(response);
        if (parsed is null)
        {
            return LlmResults.Fail<string>(IsJsonNull(response) ? UnexpectedError : DecodeFailed);
        }

        if (parsed is JsonValue scalar && LuaJson.AsString(scalar) is null)
        {
            return LlmResults.Fail<string>(UnexpectedError);
        }

        if (parsed is JsonObject table && ApiError(table) is { } error)
        {
            return LlmResults.Fail<string>(error);
        }

        if (Choices(parsed) is not { } choices)
        {
            return LlmResults.Fail<string>(InvalidFormat);
        }

        var output = new JsonObject();
        OllamaFormat.CopyWhenPresent(output, "model", model.Name is { } name ? JsonValue.Create(name) : null);
        output["object"] = parsed is JsonObject withObject && LuaJson.IsTruthy(withObject, "object") ? withObject["object"]?.DeepClone() : routeType;
        output["choices"] = choices;
        output["usage"] = parsed is JsonObject withUsage && LuaJson.IsTruthy(withUsage, "usage") ? withUsage["usage"]?.DeepClone() : new JsonObject();
        return LlmResults.Ok(CjsonText.Encode(output));
    }

    private static string? ApiError(JsonObject table)
    {
        var key = LuaJson.IsTruthy(table, "error") ? "error" : LuaJson.IsTruthy(table, "message") ? "message" : null;
        if (key is null)
        {
            return null;
        }

        return table[key] switch
        {
            JsonValue value when LuaJson.AsString(value) is { } text => "API error: " + text,
            JsonValue value when LuaJson.AsNumber(value) is { } number => "API error: " + LuaNumberText.Format(number),
            _ => UnexpectedError,
        };
    }

    private static JsonArray? Choices(JsonNode? parsed)
    {
        if (parsed is JsonArray { Count: > 0 } array && array[0] is JsonObject first && LuaJson.IsTruthy(first, "generated_text"))
        {
            return new JsonArray(Choice(first["generated_text"], 0));
        }

        if (parsed is not JsonObject table || !LuaJson.IsTruthy(table, "choices"))
        {
            return null;
        }

        var choices = new JsonArray();
        if (table["choices"] is not JsonArray items)
        {
            return choices;
        }

        for (var index = 0; index < items.Count; index++)
        {
            var message = (items[index] as JsonObject)?["message"] as JsonObject;
            var content = message is not null && LuaJson.IsTruthy(message, "content") ? message["content"] : JsonValue.Create("");
            choices.Add((JsonNode)Choice(content, index));
        }

        return choices;
    }

    private static JsonObject Choice(JsonNode? content, int index) => new()
    {
        ["message"] = new JsonObject { ["content"] = content?.DeepClone() },
        ["index"] = index,
        ["finish_reason"] = FinishReason,
    };

    private static bool IsJsonNull(string response) => response.AsSpan().Trim() is "null";
}
