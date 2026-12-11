using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using WoodRun.Llm.Drivers;
using WoodRun.Llm.Requests;
using WoodRun.Llm.Schemas;

namespace WoodRun.Llm.Client;

internal static class LlmIntrospectionPrompt
{
    private const string AssistantQuestion = "What is the message?";
    private const string NoChoices = "no 'choices' in upstream AI service response";
    private const string NoMatch = "AI response did not match specified regular expression";

    public static JsonObject Build(ILlmDriver driver, LlmModelConfig model, string request, string systemPrompt)
    {
        var messages = driver.SupportsSystemRole(model.Name)
            ? new JsonArray(Message("system", systemPrompt), Message("user", request))
            : new JsonArray(Message("user", systemPrompt), Message("assistant", AssistantQuestion), Message("user", request));
        return new JsonObject { ["messages"] = messages, ["stream"] = false };
    }

    public static LlmResult<string> ExtractContent(string response, Regex? responseMatch)
    {
        JsonNode? parsed;
        try
        {
            parsed = JsonNode.Parse(response);
        }
        catch (JsonException exception)
        {
            return LlmResults.Fail<string>("failed to convert AI response to JSON: " + exception.Message);
        }

        var first = (parsed as JsonObject)?["choices"] is JsonArray { Count: > 0 } choices ? choices[0] as JsonObject : null;
        if (LuaJson.AsString((first?["message"] as JsonObject)?["content"]) is not { } content)
        {
            return LlmResults.Fail<string>(NoChoices);
        }

        if (responseMatch is null)
        {
            return LlmResults.Ok(content);
        }

        var match = responseMatch.Match(content);
        return match.Success ? LlmResults.Ok(match.Value) : LlmResults.Fail<string>(NoMatch);
    }

    private static JsonObject Message(string role, string content) => new() { ["role"] = role, ["content"] = content };
}
