using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using WoodRun.Llm.Drivers.OpenAi;
using WoodRun.Llm.Requests;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Streaming;
using WoodRun.Pdk.Context;

namespace WoodRun.Llm.Drivers.Anthropic;

public sealed class AnthropicDriver(LlmDriverServices services) : ILlmDriver
{
    public const string VersionHeader = "anthropic-version";

    private const string JsonContentType = "application/json";
    private const string InvalidModel = "invalid model parameter";
    private const string LoggerCategory = "WoodRun.Llm";
    private const string StreamPrefix = "stream/";

    private readonly ILogger _logger = services.LoggerFactory.CreateLogger(LoggerCategory);

    public string Provider => LlmProviders.Anthropic;

    public bool StreamingHasTokenCounts => true;

    public bool StreamTokenCountsAreTotals => false;

    public bool SupportsSystemRole(string? modelName) => true;

    public LlmIdentityResult CreateIdentity(LlmConfig config) => LlmIdentityResult.None;

    public LlmResult<LlmProviderRequest> ToFormat(JsonObject request, LlmModelConfig model, string routeType)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(model);
        if (routeType == LlmRouteTypes.Preserve)
        {
            return LlmResults.Ok(new LlmProviderRequest(request, null));
        }

        LlmConfigDefaults.Merge(request, model.Options);
        if (routeType is not (LlmRouteTypes.Chat or LlmRouteTypes.Completions))
        {
            return LlmResults.Fail<LlmProviderRequest>(string.Concat("no transformer for ", model.Provider, "://", routeType));
        }

        var body = routeType == LlmRouteTypes.Chat
            ? AnthropicRequests.ToChat(request, model, _logger)
            : AnthropicRequests.ToCompletions(request, model);
        return body is null
            ? LlmResults.Fail<LlmProviderRequest>(string.Concat("error transforming to ", model.Provider, "://", routeType))
            : LlmResults.Ok(new LlmProviderRequest(body, JsonContentType));
    }

    public LlmResult<string> FromFormat(string response, LlmModelConfig model, string routeType)
    {
        ArgumentNullException.ThrowIfNull(model);
        var converted = routeType switch
        {
            LlmRouteTypes.Chat => AnthropicResponses.FromChat(response),
            LlmRouteTypes.Completions => AnthropicResponses.FromCompletions(response),
            _ => (LlmResult<string>?)null,
        };
        if (converted is not { } result)
        {
            return LlmResults.Fail<string>(string.Concat("no transformer available from format ", model.Provider, "://", routeType));
        }

        return result.Error is { } error
            ? LlmResults.Fail<string>(string.Concat("transformation failed from type ", model.Provider, "://", routeType, ": ", error))
            : result;
    }

    public LlmStreamFrame FromStreamEvent(SseEvent streamEvent, LlmModelConfig model, string routeType) =>
        FromStreamEvent(streamEvent, model, routeType, new LlmStreamState());

    public LlmStreamFrame FromStreamEvent(SseEvent streamEvent, LlmModelConfig model, string routeType, LlmStreamState streamState)
    {
        ArgumentNullException.ThrowIfNull(streamEvent);
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(streamState);
        if (routeType != LlmRouteTypes.Chat)
        {
            return new LlmStreamFrame(null, string.Concat("no transformer available from format ", model.Provider, "://", StreamPrefix, routeType));
        }

        var frame = AnthropicStreamEvents.Translate(streamEvent, model, streamState);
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
        if (context.Model.Options?.AnthropicVersion is { } version)
        {
            context.Plugin.ServiceRequest.SetHeader(VersionHeader, version);
        }

        LlmAuthInjection.ApplyHeaderAndQuery(context.Plugin, context.Config.Auth);
        return ValueTask.FromResult<string?>(null);
    }

    public void PostRequest(PluginContext context) => ArgumentNullException.ThrowIfNull(context);

    public ValueTask<LlmSubrequestResult> SubrequestAsync(LlmSubrequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var version = request.Config.Model.Options?.AnthropicVersion;
        return new OpenAiSubrequest(services.Http, Provider, version is null ? [] : [new(VersionHeader, version)]).SendAsync(request, cancellationToken);
    }
}
