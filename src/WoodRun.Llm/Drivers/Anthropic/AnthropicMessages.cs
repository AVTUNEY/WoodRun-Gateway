using System.Text;
using System.Text.Json.Nodes;
using WoodRun.Llm.Requests;

namespace WoodRun.Llm.Drivers.Anthropic;

internal static class AnthropicMessages
{
    private const string Assistant = "assistant";
    private const string User = "user";
    private const string Tool = "tool";
    private const string MessagesKey = "messages";
    private const string ContentKey = "content";
    private const string PromptOpening = "Human: ";
    private const string AssistantOpening = "Assistant: ";
    private const string TurnSeparator = "\n\n";
    private const string PromptClosing = "Assistant:";

    public static bool TryAddChat(JsonObject request, JsonObject output)
    {
        if (!LuaJson.IsTruthy(request, MessagesKey) || !LlmLuaFields.TryIterate(request[MessagesKey], out var items))
        {
            return false;
        }

        var messages = new JsonArray();
        foreach (var item in items)
        {
            if (item is not JsonObject message)
            {
                return false;
            }

            var role = LuaJson.AsString(message["role"]);
            if (role is not (Assistant or User or Tool))
            {
                LlmLuaFields.Copy(output, "system", message, ContentKey);
                continue;
            }

            if (Translate(message, role) is not { } translated)
            {
                return false;
            }

            messages.Add((JsonNode)translated);
        }

        output[MessagesKey] = messages;
        return true;
    }

    public static string? ToPrompt(JsonObject request)
    {
        if (LuaJson.IsTruthy(request, "prompt"))
        {
            return LlmLuaFields.Text(request["prompt"]) is { } prompt
                ? string.Concat(PromptOpening, prompt, TurnSeparator, PromptClosing)
                : null;
        }

        return LuaJson.IsTruthy(request, MessagesKey) && LlmLuaFields.TryIterate(request[MessagesKey], out var items)
            ? Flatten(items)
            : null;
    }

    private static JsonObject? Translate(JsonObject message, string role)
    {
        if (role == Assistant && LuaJson.IsTruthy(message, "tool_calls"))
        {
            if (!AnthropicTools.TryInjectToolCalls(message["tool_calls"], out var toolUses))
            {
                return null;
            }

            var withTools = new JsonObject { ["role"] = role };
            if (toolUses is not null)
            {
                withTools[ContentKey] = toolUses;
            }

            return withTools;
        }

        if (role != Tool)
        {
            return (JsonObject)message.DeepClone();
        }

        var result = new JsonObject { ["type"] = "tool_result" };
        LlmLuaFields.Copy(result, "tool_use_id", message, "tool_call_id");
        LlmLuaFields.Copy(result, ContentKey, message, ContentKey);
        return new JsonObject { ["role"] = User, [ContentKey] = new JsonArray(result) };
    }

    private static string? Flatten(IEnumerable<JsonNode?> items)
    {
        var prompt = new StringBuilder();
        foreach (var item in items)
        {
            if (item is not JsonObject message || LlmLuaFields.Text(message[ContentKey]) is not { } content)
            {
                return null;
            }

            var role = LuaJson.AsString(message["role"]);
            prompt.Append(role == Assistant ? AssistantOpening : role == User ? PromptOpening : "");
            prompt.Append(content).Append(TurnSeparator);
        }

        return prompt.Append(PromptClosing).ToString();
    }
}
