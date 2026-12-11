using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using WoodRun.Llm.Requests;
using WoodRun.Llm.Schemas;

namespace WoodRun.Llm.Drivers.Anthropic;

internal static class AnthropicRequests
{
    private const string ToolsKey = "tools";
    private const string ToolChoiceKey = "tool_choice";

    public static JsonObject? ToChat(JsonObject request, LlmModelConfig model, ILogger logger)
    {
        var output = new JsonObject();
        if (!AnthropicMessages.TryAddChat(request, output))
        {
            return null;
        }

        LlmLuaFields.Copy(output, "temperature", request, "temperature");
        LlmLuaFields.Copy(output, "max_tokens", request, "max_tokens");
        SetModel(output, request, model);
        LlmLuaFields.CopyOr(output, "stream", request, "stream", false);
        return AddTools(output, request) && AddToolChoice(output, request, logger) ? output : null;
    }

    public static JsonObject? ToCompletions(JsonObject request, LlmModelConfig model)
    {
        if (AnthropicMessages.ToPrompt(request) is not { } prompt)
        {
            return null;
        }

        var output = new JsonObject { ["prompt"] = prompt };
        LlmLuaFields.Copy(output, "temperature", request, "temperature");
        LlmLuaFields.Copy(output, "max_tokens_to_sample", request, "max_tokens");
        SetModel(output, request, model);
        LlmLuaFields.CopyOr(output, "stream", request, "stream", false);
        return output;
    }

    private static void SetModel(JsonObject output, JsonObject request, LlmModelConfig model)
    {
        if (model.Name is { } name)
        {
            output["model"] = name;
            return;
        }

        LlmLuaFields.Copy(output, "model", request, "model");
    }

    private static bool AddTools(JsonObject output, JsonObject request)
    {
        if (!request.ContainsKey(ToolsKey))
        {
            return true;
        }

        if (!LuaJson.IsTruthy(request, ToolsKey))
        {
            output[ToolsKey] = false;
            return true;
        }

        if (!AnthropicTools.TryToTools(request[ToolsKey], out var tools))
        {
            return false;
        }

        output[ToolsKey] = tools;
        return true;
    }

    private static bool AddToolChoice(JsonObject output, JsonObject request, ILogger logger)
    {
        if (!request.ContainsKey(ToolChoiceKey))
        {
            return true;
        }

        if (!LuaJson.IsTruthy(request, ToolChoiceKey))
        {
            output[ToolChoiceKey] = false;
            return true;
        }

        if (!AnthropicTools.TryToToolChoice(request[ToolChoiceKey], logger, out var choice))
        {
            return false;
        }

        if (choice is not null)
        {
            output[ToolChoiceKey] = choice;
        }

        return true;
    }
}
