using System.Collections.Frozen;
using System.Text.Json.Nodes;
using WoodRun.Llm.Requests;

namespace WoodRun.Llm.Drivers.Bedrock;

internal static class BedrockMessages
{
    private const string ToolResultNotJson = "failed to decode function response arguments, not JSON format";
    private const string ToolCallNotJson = "failed to decode function response arguments from assistant's message, not JSON format";
    private const string DefaultRole = "user";

    private static readonly FrozenDictionary<string, string> _roles = new Dictionary<string, string>
    {
        ["system"] = "assistant",
        ["user"] = "user",
        ["assistant"] = "assistant",
        ["tool"] = "user",
    }.ToFrozenDictionary(StringComparer.Ordinal);

    public static string? Convert(JsonNode? message, JsonArray messages, JsonArray system)
    {
        var role = LuaTables.Get(message, "role");
        var roleName = LuaJson.AsString(role);
        if (roleName == "system")
        {
            var prompt = new JsonObject();
            LuaTables.Copy(prompt, "text", message, "content");
            system.Add((JsonNode)prompt);
            return null;
        }

        var content = roleName == "tool" ? ToolResult(message) : Content(message);
        if (!content.IsSuccess)
        {
            return content.Error;
        }

        var converted = new JsonObject();
        if (MapRole(message, roleName) is { } mapped)
        {
            converted["role"] = mapped;
        }

        if (content.Value is { } value)
        {
            converted["content"] = value;
        }

        messages.Add((JsonNode)converted);
        return null;
    }

    private static string? MapRole(JsonNode? message, string? roleName) =>
        LuaTables.Get(message, "role") is null && !LuaTables.Has(message, "role") ? DefaultRole
        : roleName is null ? null
        : _roles.GetValueOrDefault(roleName);

    private static LlmResult<JsonNode?> ToolResult(JsonNode? message)
    {
        var decoded = LuaTables.Decode(LuaTables.Get(message, "content"));
        if (!decoded.IsSuccess)
        {
            return LlmResults.Fail<JsonNode?>(ToolResultNotJson);
        }

        var literal = LuaTables.IsTable(decoded.Value)
            ? new JsonObject { ["json"] = decoded.Value }
            : new JsonObject { ["json"] = new JsonObject { ["result"] = decoded.Value } };
        var result = new JsonObject();
        LuaTables.Copy(result, "toolUseId", message, "tool_call_id");
        result["content"] = new JsonArray(literal);
        LuaTables.Copy(result, "status", message, "status");
        return LlmResults.Ok<JsonNode?>(new JsonArray(new JsonObject { ["toolResult"] = result }));
    }

    private static LlmResult<JsonNode?> Content(JsonNode? message)
    {
        var content = LuaTables.Get(message, "content");
        if (LuaTables.IsTable(content))
        {
            return LlmResults.Ok<JsonNode?>(content!.DeepClone());
        }

        var toolCalls = LuaTables.Get(message, "tool_calls");
        if (LuaTables.IsTable(toolCalls))
        {
            return ToolUse(toolCalls!);
        }

        var text = new JsonObject { ["text"] = LuaTables.IsTruthy(message, "content") ? content?.DeepClone() : "" };
        return LlmResults.Ok<JsonNode?>(new JsonArray(text));
    }

    private static LlmResult<JsonNode?> ToolUse(JsonNode toolCalls)
    {
        JsonNode? content = null;
        foreach (var tool in toolCalls as JsonArray ?? [])
        {
            var function = LuaTables.Get(tool, "function");
            var inputs = LuaTables.Decode(LuaTables.Get(function, "arguments"));
            if (!inputs.IsSuccess)
            {
                return LlmResults.Fail<JsonNode?>(ToolCallNotJson);
            }

            var toolUse = new JsonObject();
            LuaTables.Copy(toolUse, "toolUseId", tool, "id");
            LuaTables.Copy(toolUse, "name", function, "name");
            toolUse["input"] = inputs.Value;
            content = new JsonArray(new JsonObject { ["toolUse"] = toolUse });
        }

        return LlmResults.Ok(content);
    }
}
