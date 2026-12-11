using System.Text.Json.Nodes;
using WoodRun.Llm.Requests;

namespace WoodRun.Llm.Drivers.Cohere;

internal static class CohereUsage
{
    private const string BilledUnits = "billed_units";
    private const string OutputTokens = "output_tokens";
    private const string InputTokens = "input_tokens";
    private const string CompletionTokens = "completion_tokens";
    private const string PromptTokens = "prompt_tokens";
    private const string TotalTokens = "total_tokens";
    private const string MissingBilledUnits = "attempt to index field 'billed_units' (a nil value)";

    public static LlmResult<JsonObject> FromBilledUnits(JsonObject response, string containerKey)
    {
        var usage = new JsonObject();
        if (!LuaJson.IsTruthy(response, containerKey) || response[containerKey] is not JsonObject container
            || !LuaJson.IsTruthy(container, BilledUnits))
        {
            return LlmResults.Ok(usage);
        }

        return Billed(usage, container[BilledUnits] as JsonObject);
    }

    public static LlmResult<JsonObject> FromGenerateMeta(JsonObject response)
    {
        var usage = new JsonObject();
        if (!LuaJson.IsTruthy(response, "meta"))
        {
            return LlmResults.Ok(usage);
        }

        var meta = response["meta"] as JsonObject;
        return LuaJson.IsTruthy(meta, BilledUnits)
            ? Billed(usage, meta![BilledUnits] as JsonObject)
            : LlmResults.Fail<JsonObject>(MissingBilledUnits);
    }

    public static JsonObject FromTokenCount(JsonObject response)
    {
        var usage = new JsonObject();
        if (!LuaJson.IsTruthy(response, "token_count"))
        {
            return usage;
        }

        var tokenCount = response["token_count"] as JsonObject;
        LlmLuaFields.Copy(usage, CompletionTokens, tokenCount, "response_tokens");
        LlmLuaFields.Copy(usage, PromptTokens, tokenCount, PromptTokens);
        LlmLuaFields.Copy(usage, TotalTokens, tokenCount, TotalTokens);
        return usage;
    }

    private static LlmResult<JsonObject> Billed(JsonObject usage, JsonObject? billed)
    {
        LlmLuaFields.Copy(usage, CompletionTokens, billed, OutputTokens);
        LlmLuaFields.Copy(usage, PromptTokens, billed, InputTokens);
        return LlmLuaFields.Sum(usage, TotalTokens, billed, OutputTokens, InputTokens) is { } error
            ? LlmResults.Fail<JsonObject>(error)
            : LlmResults.Ok(usage);
    }
}
