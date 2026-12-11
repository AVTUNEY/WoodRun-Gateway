using System.Text.Json.Nodes;
using WoodRun.Llm.Filters;
using WoodRun.Llm.Requests;
using WoodRun.Llm.Schemas;

namespace WoodRun.Llm.SharedFilters;

internal static class RequestModelResolution
{
    private const string NoPrompts = "request body doesn't contain valid prompts";
    private const string NoModel = "model parameter not found in request, nor in gateway configuration";

    public static LlmResult<LlmModelConfig> Resolve(LlmModelConfig merged, JsonObject request, string routeType)
    {
        var requestedModel = LuaJson.AsString(request["model"]);
        var model = merged.Name is null && requestedModel is not null ? merged with { Name = requestedModel } : merged;
        if (requestedModel is { Length: > 0 } && requestedModel != model.Name)
        {
            return LlmResults.Fail<LlmModelConfig>("cannot use own model - must be: " + model.Name);
        }

        if (model.Name is null && routeType != LlmRouteTypes.Preserve)
        {
            return LlmResults.Fail<LlmModelConfig>(NoModel);
        }

        return LlmResults.Ok(model);
    }

    public static string? ValidatePrompts(AiRequestState state, JsonObject request, string routeType)
    {
        if (routeType == LlmRouteTypes.Preserve)
        {
            state.PreserveMode = true;
            return null;
        }

        state.PreserveMode = false;
        return LlmRequestFormats.IsValidPrompt(request) ? null : NoPrompts;
    }

    public static string? DecideStreaming(AiFilterContext context, JsonObject request)
    {
        var streaming = context.Config.ResponseStreaming;
        if (LuaJson.IsTruthy(request, "stream") || streaming == AiPluginConfig.AlwaysStream)
        {
            request["stream"] = true;
            if (streaming == AiPluginConfig.DenyStreaming)
            {
                return "response streaming is not enabled for this LLM";
            }

            context.State.StreamMode = true;
            return null;
        }

        context.Plugin.ServiceRequest.EnableBuffering();
        context.State.StreamMode = false;
        return null;
    }
}
