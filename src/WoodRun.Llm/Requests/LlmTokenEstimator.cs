using System.Text.Json.Nodes;

namespace WoodRun.Llm.Requests;

public static class LlmTokenEstimator
{
    private const string EmptyRequest = "cannot calculate tokens on empty request";
    private const string InvalidFormat = "Invalid request format";
    private const string TextType = "text";

    public static LlmResult<double> CalculateCost(JsonObject? body, double tokensFactor)
    {
        if (body is null)
        {
            return LlmResults.Fail<double>(EmptyRequest);
        }

        var cost = 0.0;
        if (LuaJson.IsTruthy(body, "choices"))
        {
            cost = CountChoices(body["choices"], tokensFactor);
        }
        else if (LuaJson.IsTruthy(body, "messages"))
        {
            cost = CountMessages(body["messages"], tokensFactor);
        }
        else if (LuaJson.IsTruthy(body, "prompt"))
        {
            var prompt = CountPrompt(body["prompt"], tokensFactor);
            if (!prompt.IsSuccess)
            {
                return prompt;
            }

            cost = prompt.Value;
        }

        return LlmResults.Ok<double>(Math.Floor(cost + 0.5));
    }

    public static int CountWords(JsonNode? content)
    {
        if (LuaJson.AsString(content) is { } text)
        {
            return CountWords(text);
        }

        var count = 0;
        if (content is JsonArray items)
        {
            foreach (var item in items)
            {
                if (LuaJson.AsString(item?["type"]) == TextType && LuaJson.AsString(item?["text"]) is { } itemText)
                {
                    count += CountWords(itemText);
                }
            }
        }

        return count;
    }

    public static int CountWords(string text)
    {
        var count = 0;
        var inWord = false;
        foreach (var character in text)
        {
            var space = IsLuaSpace(character);
            if (!space && !inWord)
            {
                count++;
            }

            inWord = !space;
        }

        return count;
    }

    private static double CountChoices(JsonNode? choices, double factor)
    {
        var cost = 0.0;
        foreach (var choice in choices as JsonArray ?? [])
        {
            if (choice?["message"] is JsonObject message && LuaJson.IsTruthy(message, "content"))
            {
                cost += CountWords(message["content"]) * factor;
            }
            else if (choice is JsonObject choiceObject && LuaJson.IsTruthy(choiceObject, "text"))
            {
                cost += CountWords(choiceObject["text"]) * factor;
            }
        }

        return cost;
    }

    private static double CountMessages(JsonNode? messages, double factor)
    {
        var cost = 0.0;
        foreach (var message in messages as JsonArray ?? [])
        {
            cost += CountWords(message?["content"]) * factor;
        }

        return cost;
    }

    private static LlmResult<double> CountPrompt(JsonNode? prompt, double factor)
    {
        if (LuaJson.AsString(prompt) is { } text)
        {
            return LlmResults.Ok<double>(CountWords(text) * factor);
        }

        if (prompt is not JsonArray items)
        {
            return LlmResults.Fail<double>(InvalidFormat);
        }

        var count = 0.0;
        foreach (var item in items)
        {
            var itemCount = CountPromptItem(item, factor);
            if (itemCount is null)
            {
                return LlmResults.Fail<double>(InvalidFormat);
            }

            count += itemCount.Value;
        }

        return LlmResults.Ok<double>(count);
    }

    private static double? CountPromptItem(JsonNode? item, double factor)
    {
        if (LuaJson.AsString(item) is { } text)
        {
            return CountWords(text) * factor;
        }

        if (LuaJson.AsNumber(item) is not null)
        {
            return 1;
        }

        if (item is not JsonArray tokens)
        {
            return null;
        }

        var count = 0.0;
        foreach (var token in tokens)
        {
            if (LuaJson.AsNumber(token) is null)
            {
                return null;
            }

            count++;
        }

        return count;
    }

    private static bool IsLuaSpace(char character) => character is ' ' or '\t' or '\n' or '\v' or '\f' or '\r';
}
