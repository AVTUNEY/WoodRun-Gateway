using System.Text;
using System.Text.Json.Nodes;
using WoodRun.Core.Lua;
using WoodRun.Llm.Drivers.Ollama;
using WoodRun.Llm.Requests;
using WoodRun.Llm.Schemas;

namespace WoodRun.Llm.Drivers.Llama2;

internal static class Llama2RawFormat
{
    private const string JsonContentType = "application/json";
    private const string InstructionEnd = "[/INST]";
    private const string PromptPrefix = "<s> [INST] <<SYS>> You are a helpful assistant. <<SYS>> ";
    private const string PromptSuffix = " [/INST]";
    private const string DecodeFailed = "failed to decode llama2 response";
    private const string CannotParse = "cannot parse response from llama2 endpoint";
    private const string EmptyData = "response data is empty from llama2 endpoint";
    private const string SystemRole = "system";
    private const string UserRole = "user";

    private static readonly char[] _luaWhitespace = [' ', '\t', '\n', '\v', '\f', '\r'];

    public static LlmResult<LlmProviderRequest> ToRaw(JsonObject request)
    {
        var hasPrompt = LuaJson.IsTruthy(request, "prompt");
        var hasMessages = LuaJson.IsTruthy(request, "messages");
        if (hasPrompt && hasMessages)
        {
            return LlmResults.Fail<LlmProviderRequest>(OllamaFormat.PromptAndMessages);
        }

        var parameters = new JsonObject();
        OllamaFormat.CopyWhenPresent(parameters, "max_new_tokens", request["max_tokens"]);
        OllamaFormat.CopyWhenPresent(parameters, "top_p", request["top_p"]);
        OllamaFormat.CopyWhenPresent(parameters, "top_k", request["top_k"]);
        OllamaFormat.CopyWhenPresent(parameters, "temperature", request["temperature"]);
        parameters["stream"] = LuaJson.IsTruthy(request, "stream") ? request["stream"]?.DeepClone() : false;
        var raw = new JsonObject { ["parameters"] = parameters };
        if (hasMessages)
        {
            raw["inputs"] = MessagesToInstructions(request["messages"] as JsonArray ?? []);
        }
        else if (hasPrompt)
        {
            raw["inputs"] = string.Concat(PromptPrefix, Text(request["prompt"]), PromptSuffix);
        }

        return LlmResults.Ok(new LlmProviderRequest(raw, JsonContentType));
    }

    public static LlmResult<string> FromRaw(string response, string routeType)
    {
        if (OllamaFormat.Parse(response) is not { } parsed)
        {
            return LlmResults.Fail<string>(DecodeFailed);
        }

        if (parsed is not JsonObject table || table["data"] is not JsonArray { Count: <= 1 } data)
        {
            return LlmResults.Fail<string>(CannotParse);
        }

        if (data.Count == 0 || data[0] is not JsonObject first || !LuaJson.IsTruthy(first, "generated_text"))
        {
            return LlmResults.Fail<string>(EmptyData);
        }

        var answer = LastReply(Text(first["generated_text"]));
        var output = routeType == LlmRouteTypes.Chat
            ? new JsonObject
            {
                ["choices"] = new JsonArray(new JsonObject { ["message"] = new JsonObject { ["content"] = answer, ["role"] = "assistant" }, ["index"] = 0 }),
                ["object"] = "chat.completion",
            }
            : new JsonObject { ["choices"] = new JsonArray(new JsonObject { ["index"] = 0, ["text"] = answer }), ["object"] = "text_completion" };
        if (LuaJson.IsTruthy(table, "usage"))
        {
            output["usage"] = table["usage"]?.DeepClone();
        }

        return LlmResults.Ok(CjsonText.Encode(output));
    }

    private static string MessagesToInstructions(JsonArray messages)
    {
        var buffer = new StringBuilder();
        for (var index = 0; index < messages.Count; index++)
        {
            var message = messages[index] as JsonObject;
            var content = Text(message?["content"]);
            if (index == 0)
            {
                buffer.Append("<s>[INST] <<SYS>> ").Append(content).Append(" <</SYS>>");
            }
            else if (index == 1)
            {
                buffer.Append(' ').Append(content).Append(" [/INST]");
            }
            else if (LuaJson.AsString(message?["role"]) == SystemRole)
            {
                buffer.Append(' ').Append(content).Append(" </s>");
            }
            else if (LuaJson.AsString(message?["role"]) == UserRole)
            {
                buffer.Append(" <s>[INST] ").Append(content).Append(" [/INST]");
            }
        }

        return buffer.ToString();
    }

    private static string LastReply(string generated)
    {
        var position = generated.LastIndexOf(InstructionEnd, StringComparison.Ordinal);
        var reply = position < 0 ? generated : generated[(position + InstructionEnd.Length)..];
        return reply.Trim(_luaWhitespace);
    }

    private static string Text(JsonNode? node) => node switch
    {
        null => "nil",
        JsonValue value when LuaJson.AsString(value) is { } text => text,
        JsonValue value when LuaJson.AsNumber(value) is { } number => LuaNumberText.Format(number),
        _ => node.ToJsonString(),
    };
}
