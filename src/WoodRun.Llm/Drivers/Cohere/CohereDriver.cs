using System.Text.Json.Nodes;
using WoodRun.Llm.Drivers.OpenAi;
using WoodRun.Llm.Requests;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Streaming;
using WoodRun.Pdk.Context;

namespace WoodRun.Llm.Drivers.Cohere;

public sealed class CohereDriver(LlmDriverServices services) : ILlmDriver
{
    private const string JsonContentType = "application/json";
    private const string InvalidModel = "invalid model parameter";
    private const string StreamPrefix = "stream/";

    private readonly OpenAiDriver _openAi = new(services);

    public string Provider => LlmProviders.Cohere;

    public bool StreamingHasTokenCounts => true;

    public bool StreamTokenCountsAreTotals => false;

    public bool SupportsSystemRole(string? modelName) => true;

    public LlmIdentityResult CreateIdentity(LlmConfig config) => LlmIdentityResult.None;

    public LlmResult<LlmProviderRequest> ToFormat(JsonObject request, LlmModelConfig model, string routeType)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(model);
        if (LuaJson.IsTruthy(request, "tools"))
        {
            return _openAi.ToFormat(request, model, routeType);
        }

        if (routeType == LlmRouteTypes.Preserve)
        {
            return LlmResults.Ok(new LlmProviderRequest(request, null));
        }

        if (!IsSupported(routeType))
        {
            return LlmResults.Fail<LlmProviderRequest>(string.Concat("no transformer for ", model.Provider, "://", routeType));
        }

        LlmConfigDefaults.Merge(request, model.Options);
        var converted = CohereRequests.ToInference(request, model);
        if (converted.Error is { } error)
        {
            return LlmResults.Fail<LlmProviderRequest>(error == CohereRequests.PromptAndMessages
                ? error
                : string.Concat("error transforming to ", model.Provider, "://", routeType));
        }

        return LlmResults.Ok(new LlmProviderRequest(converted.Value!, JsonContentType));
    }

    public LlmResult<string> FromFormat(string response, LlmModelConfig model, string routeType)
    {
        ArgumentNullException.ThrowIfNull(model);
        if (!IsSupported(routeType))
        {
            return LlmResults.Fail<string>(string.Concat("no transformer available from format ", model.Provider, "://", routeType));
        }

        var converted = routeType == LlmRouteTypes.Chat
            ? CohereResponses.FromChat(response, model)
            : CohereResponses.FromCompletions(response, model);
        return converted.Error is { } error
            ? LlmResults.Fail<string>(string.Concat("transformation failed from type ", model.Provider, "://", routeType, ": ", error))
            : converted;
    }

    public LlmStreamFrame FromStreamEvent(SseEvent streamEvent, LlmModelConfig model, string routeType) =>
        FromStreamEvent(streamEvent, model, routeType, new LlmStreamState());

    public LlmStreamFrame FromStreamEvent(SseEvent streamEvent, LlmModelConfig model, string routeType, LlmStreamState streamState)
    {
        ArgumentNullException.ThrowIfNull(streamEvent);
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(streamState);
        if (!IsSupported(routeType))
        {
            return new LlmStreamFrame(null, string.Concat("no transformer available from format ", model.Provider, "://", StreamPrefix, routeType));
        }

        var frame = CohereStreamEvents.Translate(streamEvent, model, routeType, streamState);
        return frame.Error is { } error
            ? new LlmStreamFrame(null, string.Concat("transformation failed from type ", model.Provider, "://", StreamPrefix, routeType, ": ", error))
            : frame;
    }

    public string? PreRequest(LlmRequestContext context, JsonObject request) => null;

    public ValueTask<string?> ConfigureRequestAsync(LlmRequestContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.Model.Provider != Provider)
        {
            return ValueTask.FromResult<string?>(InvalidModel);
        }

        var operation = LlmUpstreamUrls.Operation(Provider, context.Config.RouteType);
        var url = LlmUpstreamTarget.Resolve(context, LlmUpstreamUrls.Format(Provider)!, operation?.Path);
        LlmUpstreamTarget.Apply(context, LlmUpstreamTarget.OverrideForPreserve(context, url));
        LlmAuthInjection.ApplyHeaderAndQuery(context.Plugin, context.Config.Auth);
        return ValueTask.FromResult<string?>(null);
    }

    public void PostRequest(PluginContext context) => ArgumentNullException.ThrowIfNull(context);

    public ValueTask<LlmSubrequestResult> SubrequestAsync(LlmSubrequest request, CancellationToken cancellationToken) =>
        new OpenAiSubrequest(services.Http, Provider).SendAsync(request, cancellationToken);

    private static bool IsSupported(string routeType) => routeType is LlmRouteTypes.Chat or LlmRouteTypes.Completions;
}
