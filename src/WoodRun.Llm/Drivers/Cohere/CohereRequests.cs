using System.Text.Json.Nodes;
using WoodRun.Llm.Requests;
using WoodRun.Llm.Schemas;

namespace WoodRun.Llm.Drivers.Cohere;

internal static class CohereRequests
{
    public const string PromptAndMessages = "cannot run a 'prompt' and a history of 'messages' at the same time - refer to schema";
    public const string TransformFailed = "transform failed";

    private const string Chatbot = "CHATBOT";
    private const string User = "USER";
    private const string Assistant = "assistant";
    private const string MessagesKey = "messages";
    private const string MessageKey = "message";
    private const string PromptKey = "prompt";
    private const string ContentKey = "content";

    public static LlmResult<JsonObject> ToInference(JsonObject request, LlmModelConfig model)
    {
        LlmLuaFields.Copy(request, "p", request, "top_p");
        LlmLuaFields.Copy(request, "k", request, "top_k");
        request.Remove("top_p");
        request.Remove("top_k");
        if (model.Name is { } name)
        {
            request["model"] = name;
        }

        LlmLuaFields.CopyOr(request, "stream", request, "stream", false);
        var hasPrompt = LuaJson.IsTruthy(request, PromptKey);
        var hasMessages = LuaJson.IsTruthy(request, MessagesKey);
        if (hasPrompt && hasMessages)
        {
            return LlmResults.Fail<JsonObject>(PromptAndMessages);
        }

        if (hasMessages)
        {
            return MoveMessages(request) ? LlmResults.Ok(request) : LlmResults.Fail<JsonObject>(TransformFailed);
        }

        if (hasPrompt)
        {
            request.Remove(MessagesKey);
            request.Remove(MessageKey);
        }

        return LlmResults.Ok(request);
    }

    private static bool MoveMessages(JsonObject request)
    {
        if (request[MessagesKey] is not JsonArray { Count: > 0 } messages || messages[^1] is not JsonObject last)
        {
            return false;
        }

        if (messages.Count > 1)
        {
            var history = new JsonArray();
            for (var index = 0; index < messages.Count - 1; index++)
            {
                if (messages[index] is not JsonObject message)
                {
                    return false;
                }

                history.Add((JsonNode)HistoryEntry(message));
            }

            request["chat_history"] = history;
        }

        LlmLuaFields.Copy(request, MessageKey, last, ContentKey);
        request.Remove(MessagesKey);
        return true;
    }

    private static JsonObject HistoryEntry(JsonObject message)
    {
        var role = LuaJson.AsString(message["role"]);
        var entry = new JsonObject { ["role"] = role is Assistant or Chatbot ? Chatbot : User };
        LlmLuaFields.Copy(entry, MessageKey, message, ContentKey);
        return entry;
    }
}
