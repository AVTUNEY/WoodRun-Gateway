using System.Text;
using System.Text.Json.Nodes;
using WoodRun.Core.Lua;
using WoodRun.Llm.Requests;

namespace WoodRun.Llm.Drivers.Anthropic;

internal static class AnthropicResponses
{
    public const string DecodeFailed = "failed to decode anthropic response";
    public const string MissingContent = "'content' not in anthropic://llm/v1/chat response";
    public const string MissingCompletion = "'completion' not in anthropic://llm/v1/chat response";
    public const string NoUsage = "no usage data returned from upstream";

    private const string BadContent = "bad argument #1 to 'ipairs' (table expected)";
    private const string BadText = "bad argument #1 to 'put' (string expected)";
    private const string ContentKey = "content";
    private const string UsageKey = "usage";
    private const string TextSeparator = "\n";

    public static LlmResult<string> FromChat(string response)
    {
        if (LlmLuaFields.Decode(response) is not { } table)
        {
            return LlmResults.Fail<string>(DecodeFailed);
        }

        if (!LuaJson.IsTruthy(table, ContentKey))
        {
            return LlmResults.Fail<string>(MissingContent);
        }

        var message = Message(table[ContentKey]);
        if (message.Error is { } messageError)
        {
            return LlmResults.Fail<string>(messageError);
        }

        var choice = new JsonObject { ["index"] = 0, ["message"] = message.Value };
        AnthropicStopReasons.SetFinishReason(choice, table);
        var output = new JsonObject { ["choices"] = new JsonArray(choice) };
        var usage = Usage(table);
        if (usage.Error is { } usageError)
        {
            return LlmResults.Fail<string>(usageError);
        }

        output[UsageKey] = usage.Value;
        LlmLuaFields.Copy(output, "model", table, "model");
        output["object"] = "chat.completion";
        return LlmResults.Ok(CjsonText.Encode(output));
    }

    public static LlmResult<string> FromCompletions(string response)
    {
        if (LlmLuaFields.Decode(response) is not { } table)
        {
            return LlmResults.Fail<string>(DecodeFailed);
        }

        if (!LuaJson.IsTruthy(table, "completion"))
        {
            return LlmResults.Fail<string>(MissingCompletion);
        }

        var choice = new JsonObject { ["index"] = 0, ["text"] = table["completion"]?.DeepClone() };
        AnthropicStopReasons.SetFinishReason(choice, table);
        var output = new JsonObject { ["choices"] = new JsonArray(choice) };
        LlmLuaFields.Copy(output, "model", table, "model");
        output["object"] = "text_completion";
        return LlmResults.Ok(CjsonText.Encode(output));
    }

    private static LlmResult<JsonObject> Message(JsonNode? content)
    {
        if (!LlmLuaFields.TryIterate(content, out var items))
        {
            return LlmResults.Fail<JsonObject>(BadContent);
        }

        var blocks = new List<JsonNode?>(items);
        if (ExtractText(blocks) is not { } text)
        {
            return LlmResults.Fail<JsonObject>(BadText);
        }

        var message = new JsonObject { ["role"] = "assistant", [ContentKey] = text };
        if (ExtractToolCalls(blocks) is { } toolCalls)
        {
            message["tool_calls"] = toolCalls;
        }

        return LlmResults.Ok(message);
    }

    private static LlmResult<JsonNode> Usage(JsonObject table)
    {
        if (!LuaJson.IsTruthy(table, UsageKey))
        {
            return LlmResults.Ok<JsonNode>(NoUsage);
        }

        var source = table[UsageKey] as JsonObject;
        var usage = new JsonObject();
        LlmLuaFields.Copy(usage, "prompt_tokens", source, "input_tokens");
        LlmLuaFields.Copy(usage, "completion_tokens", source, "output_tokens");
        if (LuaJson.IsTruthy(source, "input_tokens") && LuaJson.IsTruthy(source, "output_tokens")
            && LlmLuaFields.Sum(usage, "total_tokens", source, "input_tokens", "output_tokens") is { } error)
        {
            return LlmResults.Fail<JsonNode>(error);
        }

        return LlmResults.Ok<JsonNode>(usage);
    }

    private static string? ExtractText(List<JsonNode?> blocks)
    {
        var text = new StringBuilder();
        for (var index = 0; index < blocks.Count; index++)
        {
            if (blocks[index] is not JsonObject block || !LuaJson.IsTruthy(block, "text"))
            {
                continue;
            }

            if (LlmLuaFields.Text(block["text"]) is not { } part)
            {
                return null;
            }

            text.Append(index == 0 ? "" : TextSeparator).Append(part);
        }

        return text.ToString();
    }

    private static JsonArray? ExtractToolCalls(List<JsonNode?> blocks)
    {
        JsonArray? toolCalls = null;
        foreach (var node in blocks)
        {
            if (node is not JsonObject block || LuaJson.AsString(block["type"]) != "tool_use")
            {
                continue;
            }

            var function = new JsonObject();
            LlmLuaFields.Copy(function, "name", block, "name");
            function["arguments"] = CjsonText.Encode(block["input"]);
            var call = new JsonObject();
            LlmLuaFields.Copy(call, "id", block, "id");
            call["type"] = "function";
            call["function"] = function;
            toolCalls ??= [];
            toolCalls.Add((JsonNode)call);
        }

        return toolCalls;
    }
}
