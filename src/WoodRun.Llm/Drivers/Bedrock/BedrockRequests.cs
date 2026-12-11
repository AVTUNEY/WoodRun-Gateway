using System.Text.Json.Nodes;
using WoodRun.Llm.Schemas;

namespace WoodRun.Llm.Drivers.Bedrock;

internal static class BedrockRequests
{
    public const string DefaultAnthropicVersion = "bedrock-2023-05-31";

    private const string QuirkArrayIndex = "1";

    public static LlmResult<JsonObject> ToConverse(JsonObject request, LlmModelConfig model)
    {
        var converse = new JsonObject { ["anthropic_version"] = model.Options?.AnthropicVersion ?? DefaultAnthropicVersion };
        if (request["messages"] is JsonArray { Count: > 0 } messages)
        {
            var error = ConvertMessages(converse, messages, model.Name);
            if (error is not null)
            {
                return LlmResults.Fail<JsonObject>(error);
            }
        }

        converse["inferenceConfig"] = InferenceConfig(request);
        LuaTables.Copy(converse, "guardrailConfig", request, "guardrailConfig");
        if (ToolConfig(request) is { } toolConfig)
        {
            converse["toolConfig"] = toolConfig;
        }

        var bedrock = request["bedrock"];
        if (LuaTables.IsTruthy(bedrock, "additionalModelRequestFields"))
        {
            converse["additionalModelRequestFields"] = new JsonArray(LuaTables.Get(bedrock, "additionalModelRequestFields")?.DeepClone());
        }

        return LlmResults.Ok(converse);
    }

    private static string? ConvertMessages(JsonObject converse, JsonArray messages, string? modelName)
    {
        var converted = new JsonArray();
        var system = new JsonArray();
        foreach (var message in messages)
        {
            if (BedrockMessages.Convert(message, converted, system) is { } error)
            {
                return error;
            }
        }

        if (converted.Count > 0)
        {
            converse["messages"] = converted;
        }

        if (system.Count == 0)
        {
            return null;
        }

        if (BedrockSystemRoles.IsUnsupported(modelName))
        {
            return "system prompts are unsupported for model '" + modelName;
        }

        converse["system"] = system;
        return null;
    }

    private static JsonObject InferenceConfig(JsonObject request)
    {
        var config = new JsonObject();
        LuaTables.Copy(config, "maxTokens", request, "max_tokens");
        LuaTables.Copy(config, "stopSequences", request, "stop");
        LuaTables.Copy(config, "temperature", request, "temperature");
        LuaTables.Copy(config, "topP", request, "top_p");
        return config;
    }

    private static JsonNode? ToolConfig(JsonObject request)
    {
        var bedrock = request["bedrock"];
        var hasLegacy = LuaTables.IsTruthy(bedrock, "toolConfig");
        var converted = request["tools"] is JsonArray { Count: > 0 } tools ? BedrockTools.ToBedrock(tools) : null;
        if (converted is null)
        {
            return hasLegacy ? new JsonArray(LuaTables.Get(bedrock, "toolConfig")?.DeepClone())
                : request["tools"] is JsonArray { Count: > 0 } ? new JsonObject()
                : null;
        }

        var toolConfig = new JsonObject();
        if (hasLegacy)
        {
            toolConfig[QuirkArrayIndex] = LuaTables.Get(bedrock, "toolConfig")?.DeepClone();
        }

        toolConfig["tools"] = converted;
        return toolConfig;
    }
}
