using System.Collections.Frozen;
using System.Text.Json.Nodes;
using WoodRun.Core.Lua;
using WoodRun.Llm.Drivers;
using WoodRun.Llm.Requests;

namespace WoodRun.Llm.Adapters.Gemini;

internal static class GeminiNativeMessages
{
    private static readonly FrozenDictionary<string, string> _roles = new Dictionary<string, string>
    {
        ["human"] = "user",
        ["model"] = "assistant",
        ["function"] = "tool",
    }.ToFrozenDictionary(StringComparer.Ordinal);

    public static JsonArray Extract(JsonArray contents, JsonNode? systemInstruction)
    {
        var messages = new JsonArray();
        foreach (var content in contents)
        {
            messages.Add((JsonNode)ToOpenAi(content));
        }

        if (SystemText(systemInstruction) is { Found: true } text)
        {
            var system = new JsonObject { ["role"] = "system", ["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = text.Value?.DeepClone() }) };
            messages.Insert(0, system);
        }

        return messages;
    }

    public static JsonObject ToOpenAi(JsonNode? message)
    {
        var converted = new JsonObject();
        if (LuaJson.AsString(LuaTables.Get(message, "role")) is { } role)
        {
            converted["role"] = _roles.GetValueOrDefault(role, role);
        }

        switch (LuaTables.Get(message, "parts"))
        {
            case JsonArray { Count: > 0 } parts:
                AddParts(converted, parts);
                break;
            case JsonObject { Count: > 0 } single:
                AddSingle(converted, single);
                break;
        }

        return converted;
    }

    private static void AddParts(JsonObject message, JsonArray parts)
    {
        foreach (var part in parts)
        {
            var converted = GeminiNativeParts.ToOpenAi(part);
            if (LuaTables.IsTruthy(part, "functionCall"))
            {
                Append(message, "tool_calls", converted);
            }
            else if (LuaTables.IsTruthy(part, "function_response"))
            {
                var response = LuaTables.Get(part, "function_response");
                message["content"] = LuaTables.IsTruthy(response, "response") ? LuaTables.Get(LuaTables.Get(response, "response"), "content")?.DeepClone() : null;
                RemoveWhenAbsent(message, response);
            }
            else
            {
                Append(message, "content", converted);
            }
        }
    }

    private static void AddSingle(JsonObject message, JsonObject part)
    {
        if (LuaTables.IsTruthy(part, "functionCall"))
        {
            Append(message, "tool_calls", part["functionCall"]?.DeepClone());
        }
        else if (LuaTables.IsTruthy(part, "function_response"))
        {
            var response = LuaTables.Get(part, "function_response");
            message["content"] = CjsonText.Encode(LuaTables.IsTruthy(response, "response") ? LuaTables.Get(LuaTables.Get(response, "response"), "content") : null);
        }
        else
        {
            Append(message, "content", GeminiNativeParts.ToOpenAi(part));
        }
    }

    private static void RemoveWhenAbsent(JsonObject message, JsonNode? response)
    {
        if (!LuaTables.IsTruthy(response, "response") || !LuaTables.Has(LuaTables.Get(response, "response"), "content"))
        {
            message.Remove("content");
        }
    }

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

    private static (bool Found, JsonNode? Value) SystemText(JsonNode? systemInstruction)
    {
        var parts = LuaTables.Get(systemInstruction, "parts");
        var holder = parts switch
        {
            JsonArray { Count: > 0 } list => list[0],
            JsonObject { Count: > 0 } single => single,
            _ => null,
        };
        return LuaTables.IsTruthy(holder, "text") ? (true, LuaTables.Get(holder, "text")) : (false, null);
    }
}
