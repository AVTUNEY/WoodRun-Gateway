using System.Collections.Frozen;
using System.Text.Json.Nodes;
using WoodRun.Core.Lua;
using WoodRun.Llm.Drivers;
using WoodRun.Llm.Requests;

namespace WoodRun.Llm.Adapters.Bedrock;

internal static class BedrockNativeMessages
{
    private static readonly FrozenDictionary<string, string> _roles = new Dictionary<string, string>
    {
        ["user"] = "user",
        ["assistant"] = "assistant",
        ["tool"] = "tool",
    }.ToFrozenDictionary(StringComparer.Ordinal);

    public static JsonArray Extract(JsonArray messages, JsonNode? system)
    {
        var converted = new JsonArray();
        foreach (var message in messages)
        {
            converted.Add((JsonNode)ToOpenAi(message));
        }

        if (system is JsonArray { Count: > 0 } prompts && LuaTables.IsTruthy(prompts[0], "text"))
        {
            var text = new JsonObject { ["type"] = "text", ["text"] = LuaTables.Get(prompts[0], "text")?.DeepClone() };
            converted.Insert(0, new JsonObject { ["role"] = "system", ["content"] = new JsonArray(text) });
        }

        return converted;
    }

    private static JsonObject ToOpenAi(JsonNode? message)
    {
        var converted = new JsonObject();
        if (LuaJson.AsString(LuaTables.Get(message, "role")) is { } role)
        {
            converted["role"] = _roles.GetValueOrDefault(role, role);
        }

        if (LuaTables.Get(message, "content") is not JsonArray { Count: > 0 } content)
        {
            return converted;
        }

        foreach (var part in content)
        {
            AddPart(converted, part);
        }

        return converted;
    }

    private static void AddPart(JsonObject message, JsonNode? part)
    {
        if (LuaTables.IsTruthy(part, "toolUse"))
        {
            Append(message, "tool_calls", ToolUse(LuaTables.Get(part, "toolUse")));
        }
        else if (LuaTables.IsTruthy(part, "toolResult"))
        {
            var result = LuaTables.Get(part, "toolResult");
            message["role"] = "tool";
            message["content"] = CjsonText.Encode(ToolResultContent(LuaTables.Get(result, "content")));
            message.Remove("tool_call_id");
            LuaTables.Copy(message, "tool_call_id", result, "toolUseId");
        }
        else
        {
            Append(message, "content", Part(part));
        }
    }

    private static JsonObject? Part(JsonNode? part)
    {
        if (LuaTables.IsTruthy(part, "text"))
        {
            return new JsonObject { ["type"] = "text", ["text"] = LuaTables.Get(part, "text")?.DeepClone() };
        }

        if (!LuaTables.IsTruthy(part, "image"))
        {
            return null;
        }

        var image = LuaTables.Get(part, "image");
        var bytes = LuaTables.IsTruthy(image, "source") ? LuaTables.Get(LuaTables.Get(image, "source"), "bytes") : null;
        var url = string.Concat("data:image/", LuaText(LuaTables.Get(image, "format")), ";base64,", LuaText(bytes));
        return new JsonObject { ["type"] = "image_url", ["image_url"] = new JsonObject { ["url"] = url } };
    }

    private static JsonObject ToolUse(JsonNode? toolUse)
    {
        var call = new JsonObject();
        LuaTables.Copy(call, "id", toolUse, "toolUseId");
        var function = new JsonObject();
        LuaTables.Copy(function, "name", toolUse, "name");
        var input = LuaTables.IsTruthy(toolUse, "input") ? LuaTables.Get(toolUse, "input") : new JsonObject();
        function["arguments"] = CjsonText.Encode(input);
        call["function"] = function;
        call["type"] = "function";
        return call;
    }

    private static JsonNode? ToolResultContent(JsonNode? content) =>
        content is JsonArray { Count: > 0 } list && LuaTables.IsTruthy(list[0], "json") ? LuaTables.Get(list[0], "json") : content;

    private static void Append(JsonObject message, string key, JsonNode? value)
    {
        if (message[key] is not JsonArray list)
        {
            list = [];
            message[key] = list;
        }

        if (value is not null)
        {
            list.Add(value);
        }
    }

    private static string LuaText(JsonNode? value) => value is null ? "nil" : LuaJson.AsString(value) ?? value.ToJsonString();
}
