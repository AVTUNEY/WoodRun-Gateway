using System.Text.Json.Nodes;
using WoodRun.Core.Lua;
using WoodRun.Llm.Schemas;

namespace WoodRun.Llm.Drivers.Bedrock;

internal static class BedrockResponses
{
    private const string DecodeFailed = "failed to decode response from Bedrock";
    private const string NoCandidates = "no generation candidates received from Bedrock, or max_tokens too short";

    public static LlmResult<string> FromConverse(string response, LlmModelConfig model)
    {
        var decoded = LuaTables.Decode(response);
        if (!decoded.IsSuccess)
        {
            return LlmResults.Fail<string>(DecodeFailed);
        }

        var parsed = decoded.Value;
        if (LuaTables.Get(LuaTables.Get(LuaTables.Get(parsed, "output"), "message"), "content") is not JsonArray { Count: > 0 } content)
        {
            return LlmResults.Fail<string>(NoCandidates);
        }

        var client = new JsonObject
        {
            ["choices"] = new JsonArray(Choice(parsed, content)),
            ["object"] = "chat.completion",
        };
        if (model.Name is { } name)
        {
            client["model"] = name;
        }

        if (LuaTables.Get(parsed, "usage") is JsonObject usage)
        {
            client["usage"] = Usage(usage);
        }

        LuaTables.Copy(client, "trace", parsed, "trace");
        return LlmResults.Ok(CjsonText.Encode(client));
    }

    private static JsonObject Choice(JsonNode? parsed, JsonArray content)
    {
        var message = new JsonObject { ["role"] = "assistant" };
        LuaTables.Copy(message, "content", content[0], "text");
        if (BedrockTools.FromBedrock(content) is { } toolCalls)
        {
            message["tool_calls"] = toolCalls;
        }

        return new JsonObject
        {
            ["index"] = 0,
            ["message"] = message,
            ["finish_reason"] = BedrockStopReasons.ToOpenAi(LuaTables.Get(parsed, "stopReason")),
        };
    }

    private static JsonObject Usage(JsonObject usage)
    {
        var converted = new JsonObject();
        LuaTables.Copy(converted, "prompt_tokens", usage, "inputTokens");
        LuaTables.Copy(converted, "completion_tokens", usage, "outputTokens");
        LuaTables.Copy(converted, "total_tokens", usage, "totalTokens");
        return converted;
    }
}
