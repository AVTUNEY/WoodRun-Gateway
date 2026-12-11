using System.Text.Json.Nodes;
using WoodRun.Core.Lua;
using WoodRun.Llm.Requests;
using WoodRun.Llm.Schemas;

namespace WoodRun.Llm.Drivers.Cohere;

internal static class CohereResponses
{
    public const string DecodeFailed = "failed to decode cohere response";
    public const string MissingText = "'text' or 'generations' missing from cohere response body";

    private const string BadGenerations = "bad argument #1 to 'ipairs' (table expected)";
    private const string ChatObject = "chat.completion";
    private const string CompletionObject = "text_completion";
    private const string Stop = "stop";

    public static LlmResult<string> FromChat(string response, LlmModelConfig model)
    {
        if (LlmLuaFields.Decode(response) is not { } table)
        {
            return LlmResults.Fail<string>(DecodeFailed);
        }

        if (IsGenerate(table))
        {
            return Generations(table, model, CohereUsage.FromBilledUnits(table, "meta"));
        }

        if (LuaJson.IsTruthy(table, "text"))
        {
            return Encode(ChatText(table, model), CohereUsage.FromBilledUnits(table, "meta"));
        }

        return LuaJson.IsTruthy(table, "message")
            ? Encode(ChatMessage(table, model), CohereUsage.FromBilledUnits(table, "usage"))
            : LlmResults.Fail<string>(MissingText);
    }

    public static LlmResult<string> FromCompletions(string response, LlmModelConfig model)
    {
        if (LlmLuaFields.Decode(response) is not { } table)
        {
            return LlmResults.Fail<string>(DecodeFailed);
        }

        if (IsGenerate(table))
        {
            return Generations(table, model, CohereUsage.FromGenerateMeta(table));
        }

        return LuaJson.IsTruthy(table, "text")
            ? Encode(ChatText(table, model), LlmResults.Ok(CohereUsage.FromTokenCount(table)))
            : LlmResults.Fail<string>(MissingText);
    }

    private static bool IsGenerate(JsonObject table) => LuaJson.IsTruthy(table, "prompt") && LuaJson.IsTruthy(table, "generations");

    private static LlmResult<string> Generations(JsonObject table, LlmModelConfig model, LlmResult<JsonObject> usage)
    {
        if (!LlmLuaFields.TryIterate(table["generations"], out var generations))
        {
            return LlmResults.Fail<string>(BadGenerations);
        }

        var choices = new JsonArray();
        foreach (var node in generations)
        {
            var choice = new JsonObject { ["index"] = choices.Count };
            LlmLuaFields.Copy(choice, "text", node as JsonObject, "text");
            choice["finish_reason"] = Stop;
            choices.Add((JsonNode)choice);
        }

        return Encode(Envelope(choices, CompletionObject, model, table, "id"), usage);
    }

    private static JsonObject ChatText(JsonObject table, LlmModelConfig model)
    {
        var message = new JsonObject { ["role"] = "assistant" };
        LlmLuaFields.Copy(message, "content", table, "text");
        var choice = new JsonObject { ["index"] = 0, ["message"] = message, ["finish_reason"] = Stop };
        return Envelope(new JsonArray(choice), ChatObject, model, table, "generation_id");
    }

    private static JsonObject ChatMessage(JsonObject table, LlmModelConfig model)
    {
        var source = table["message"] as JsonObject;
        var message = new JsonObject { ["role"] = "assistant" };
        LlmLuaFields.Copy(message, "content", source, LuaJson.IsTruthy(source, "tool_plan") ? "tool_plan" : "content");
        LlmLuaFields.Copy(message, "tool_calls", source, "tool_calls");
        var choice = new JsonObject { ["index"] = 0, ["message"] = message };
        LlmLuaFields.Copy(choice, "finish_reason", table, "finish_reason");
        return Envelope(new JsonArray(choice), ChatObject, model, table, "id");
    }

    private static JsonObject Envelope(JsonArray choices, string objectName, LlmModelConfig model, JsonObject table, string idKey)
    {
        var output = new JsonObject { ["choices"] = choices, ["object"] = objectName };
        if (model.Name is { } name)
        {
            output["model"] = name;
        }

        LlmLuaFields.Copy(output, "id", table, idKey);
        return output;
    }

    private static LlmResult<string> Encode(JsonObject output, LlmResult<JsonObject> usage)
    {
        if (usage.Error is { } error)
        {
            return LlmResults.Fail<string>(error);
        }

        output["usage"] = usage.Value;
        return LlmResults.Ok(CjsonText.Encode(output));
    }
}
