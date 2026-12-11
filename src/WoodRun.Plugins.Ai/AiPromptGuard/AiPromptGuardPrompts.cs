using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Llm.Requests;

namespace WoodRun.Plugins.Ai.AiPromptGuard;

internal static class AiPromptGuardPrompts
{
    public const string BadFormat = "ai-prompt-guard only supports llm/v1/chat or llm/v1/completions prompts";

    private const string UserRole = "user";
    private const char Separator = ' ';
    private const string NotIndexable = "attempt to index a message that is not a table";

    public static (string? Prompts, AiPromptGuardVerdict Failure) Collect(JsonObject request, bool justPickLatest, bool matchAllRoles)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request["messages"] is JsonArray or JsonObject)
        {
            return FromMessages(request["messages"] as JsonArray, justPickLatest, matchAllRoles);
        }

        return LuaJson.AsString(request["prompt"]) is { } prompt
            ? (prompt, AiPromptGuardVerdict.Allowed)
            : (null, AiPromptGuardVerdict.Reject(BadFormat));
    }

    private static (string? Prompts, AiPromptGuardVerdict Failure) FromMessages(JsonArray? messages, bool justPickLatest, bool matchAllRoles)
    {
        var buffer = new StringBuilder();
        for (var index = (messages?.Count ?? 0) - 1; index >= 0; index--)
        {
            var message = messages![index];
            if (!IsIndexable(message))
            {
                return (null, AiPromptGuardVerdict.Fail(NotIndexable));
            }

            var role = LuaJson.AsString((message as JsonObject)?["role"]);
            if (role is null)
            {
                return (null, AiPromptGuardVerdict.Reject(BadFormat));
            }

            if (role != UserRole && !matchAllRoles)
            {
                continue;
            }

            if (LuaJson.AsString(message!["content"]) is not { } content)
            {
                return (null, AiPromptGuardVerdict.Reject(BadFormat));
            }

            buffer.Append(content);
            if (justPickLatest)
            {
                break;
            }

            buffer.Append(Separator);
        }

        return (buffer.ToString(), AiPromptGuardVerdict.Allowed);
    }

    private static bool IsIndexable(JsonNode? message) =>
        message is JsonObject or JsonArray || message is JsonValue value && value.GetValueKind() == JsonValueKind.String;
}
