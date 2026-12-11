using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using WoodRun.Core.Lua;
using WoodRun.Llm.Requests;

namespace WoodRun.Llm.Drivers.Anthropic;

internal static class AnthropicTools
{
    private const string FunctionKey = "function";

    public static bool TryToTools(JsonNode? openAiTools, out JsonArray tools)
    {
        tools = [];
        if (!LlmLuaFields.TryIterate(openAiTools, out var items))
        {
            return false;
        }

        foreach (var item in items)
        {
            if (item is not JsonObject tool || !LuaJson.IsTruthy(tool, FunctionKey))
            {
                continue;
            }

            if (tool[FunctionKey] is not JsonObject function)
            {
                return false;
            }

            var converted = (JsonObject)function.DeepClone();
            LlmLuaFields.Copy(converted, "input_schema", function, "parameters");
            converted.Remove("parameters");
            tools.Add((JsonNode)converted);
        }

        return true;
    }

    public static bool TryToToolChoice(JsonNode? openAiChoice, ILogger logger, out JsonObject? choice)
    {
        choice = null;
        switch (openAiChoice)
        {
            case JsonValue value when value.GetValueKind() == JsonValueKind.String:
                choice = FromString(value.GetValue<string>(), logger);
                return true;
            case JsonObject table:
                return TryFromTable(table, logger, out choice);
            case JsonArray table:
                AnthropicLog.InvalidToolChoiceTable(logger, CjsonText.Encode(table));
                return true;
            default:
                AnthropicLog.InvalidToolChoiceType(logger, LuaTypeName(openAiChoice));
                return true;
        }
    }

    public static bool TryInjectToolCalls(JsonNode? toolCalls, out JsonArray? toolUses)
    {
        toolUses = null;
        if (!LlmLuaFields.TryIterate(toolCalls, out var items))
        {
            return false;
        }

        foreach (var item in items)
        {
            if (item is not JsonObject call || call[FunctionKey] is not JsonObject function)
            {
                return false;
            }

            var toolUse = new JsonObject { ["type"] = "tool_use" };
            LlmLuaFields.Copy(toolUse, "id", call, "id");
            LlmLuaFields.Copy(toolUse, "name", function, "name");
            if (DecodeArguments(function["arguments"]) is { } input)
            {
                toolUse["input"] = input;
            }

            toolUses ??= [];
            toolUses.Add((JsonNode)toolUse);
        }

        return true;
    }

    private static JsonObject? FromString(string choice, ILogger logger)
    {
        switch (choice)
        {
            case "required":
                return new JsonObject { ["type"] = "any" };
            case "none" or "auto":
                return new JsonObject { ["type"] = choice };
            default:
                AnthropicLog.InvalidToolChoiceString(logger, choice);
                return null;
        }
    }

    private static bool TryFromTable(JsonObject table, ILogger logger, out JsonObject? choice)
    {
        choice = null;
        if (LuaJson.AsString(table["type"]) == FunctionKey)
        {
            var function = table[FunctionKey];
            if (function is JsonObject named && LuaJson.IsTruthy(named, "name"))
            {
                choice = new JsonObject { ["type"] = "tool", ["name"] = named["name"]?.DeepClone() };
                return true;
            }

            if (function is not (JsonObject or JsonArray) && LuaJson.AsString(function) is null)
            {
                return false;
            }
        }

        AnthropicLog.InvalidToolChoiceTable(logger, CjsonText.Encode(table));
        return true;
    }

    private static JsonNode? DecodeArguments(JsonNode? arguments)
    {
        if (LuaJson.AsString(arguments) is not { } text)
        {
            return null;
        }

        try
        {
            return JsonNode.Parse(text);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string LuaTypeName(JsonNode? node) => node switch
    {
        null => "userdata",
        JsonValue value when value.GetValueKind() == JsonValueKind.Number => "number",
        _ => "boolean",
    };
}
