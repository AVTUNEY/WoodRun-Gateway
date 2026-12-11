using System.Collections.Frozen;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Llm.Requests;

namespace WoodRun.Llm.Drivers.Gemini;

internal sealed class GeminiMessages
{
    private const string DefaultRole = "user";
    private const string FunctionRole = "function";
    private const string ToolResponseName = "get_product_info";

    private static readonly FrozenDictionary<string, string> _roles = new Dictionary<string, string>
    {
        ["system"] = "system",
        ["user"] = "user",
        ["assistant"] = "model",
    }.ToFrozenDictionary(StringComparer.Ordinal);

    public JsonArray? Contents { get; private set; }

    public StringBuilder? SystemPrompt { get; private set; }

    public string? Add(JsonNode? message, int position)
    {
        var role = LuaJson.AsString(LuaTables.Get(message, "role"));
        if (role == "system")
        {
            return AppendSystem(LuaTables.Get(message, "content"), LuaTables.IsTruthy(message, "content"));
        }

        if (role == "tool")
        {
            return AppendFunction(ToolResponse(message));
        }

        if (role == "assistant" && LuaTables.Get(message, "tool_calls") is JsonArray { Count: > 0 } toolCalls)
        {
            return FunctionCalls(toolCalls) is { } calls ? AppendFunction(calls) : GeminiParts.UncaughtLuaError;
        }

        Contents ??= [];
        var parts = Parts(LuaTables.Get(message, "content"), position);
        if (!parts.IsSuccess)
        {
            return parts.Error;
        }

        var converted = new JsonObject();
        if (MapRole(message, role) is { } mapped)
        {
            converted["role"] = mapped;
        }

        converted["parts"] = parts.Value;
        Contents.Add((JsonNode)converted);
        return null;
    }

    private string? AppendSystem(JsonNode? content, bool present)
    {
        SystemPrompt ??= new StringBuilder();
        var text = !present ? ""
            : content is JsonValue scalar && scalar.GetValueKind() == JsonValueKind.String ? scalar.GetValue<string>()
            : content is JsonValue number && number.GetValueKind() == JsonValueKind.Number ? number.GetValue<double>().ToString(CultureInfo.InvariantCulture)
            : null;
        if (text is null)
        {
            return GeminiParts.UncaughtLuaError;
        }

        SystemPrompt.Append(text);
        return null;
    }

    private string? AppendFunction(JsonArray parts)
    {
        if (Contents is null)
        {
            return GeminiParts.UncaughtLuaError;
        }

        Contents.Add((JsonNode)new JsonObject { ["role"] = FunctionRole, ["parts"] = parts });
        return null;
    }

    private static JsonArray ToolResponse(JsonNode? message)
    {
        JsonNode content = LuaTables.Has(message, "content") ? new JsonArray(LuaTables.Get(message, "content")?.DeepClone()) : new JsonObject();
        var response = new JsonObject { ["response"] = new JsonObject { ["content"] = content }, ["name"] = ToolResponseName };
        return new JsonArray(new JsonObject { ["function_response"] = response });
    }

    private static JsonArray? FunctionCalls(JsonArray toolCalls)
    {
        var calls = new JsonArray();
        foreach (var toolCall in toolCalls)
        {
            if (LuaTables.Get(toolCall, "function") is not JsonObject function)
            {
                return null;
            }

            var call = new JsonObject();
            LuaTables.Copy(call, "name", function, "name");
            calls.Add((JsonNode)new JsonObject { ["function_call"] = call });
        }

        return calls;
    }

    private static string? MapRole(JsonNode? message, string? role) =>
        !LuaTables.Has(message, "role") ? DefaultRole : role is null ? null : _roles.GetValueOrDefault(role);

    private static LlmResult<JsonNode> Parts(JsonNode? content, int position)
    {
        if (content is JsonValue scalar && scalar.GetValueKind() == JsonValueKind.String)
        {
            return LlmResults.Ok<JsonNode>(new JsonArray(new JsonObject { ["text"] = scalar.GetValue<string>() }));
        }

        if (content is JsonArray { Count: > 0 } list)
        {
            return ArrayParts(list, position);
        }

        return LuaTables.IsTable(content)
            ? LlmResults.Fail<JsonNode>(string.Concat("message at position ", Number(position), " does not match expected array format"))
            : LlmResults.Ok<JsonNode>(new JsonObject());
    }

    private static LlmResult<JsonNode> ArrayParts(JsonArray list, int position)
    {
        var parts = new JsonArray();
        for (var index = 0; index < list.Count; index++)
        {
            var part = GeminiParts.ToGemini(list[index]);
            if (part.Value is not { } converted)
            {
                return LlmResults.Fail<JsonNode>(part.Error ?? string.Concat("message at position ", Number(position), ", part at position ", Number(index + 1), " does not match expected OpenAI format"));
            }

            parts.Add((JsonNode)converted);
        }

        return LlmResults.Ok<JsonNode>(parts);
    }

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
}
