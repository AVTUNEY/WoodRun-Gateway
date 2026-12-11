using System.Text.Json.Nodes;
using WoodRun.Llm.Requests;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Streaming;
using WoodRun.Pdk.Context;

namespace WoodRun.Llm.Drivers.OpenAi;

public sealed class OpenAiDriver(LlmDriverServices services) : ILlmDriver
{
    private const string JsonContentType = "application/json";
    private const string InvalidModel = "invalid model parameter";
    private const string SetCookieHeader = "Set-Cookie";
    private const string AcceptEncodingHeader = "Accept-Encoding";
    private const string AcceptEncodingValue = "gzip, identity";

    public string Provider => LlmProviders.OpenAi;

    public bool StreamingHasTokenCounts => false;

    public bool StreamTokenCountsAreTotals => false;

    public bool SupportsSystemRole(string? modelName) => true;

    public LlmIdentityResult CreateIdentity(LlmConfig config) => LlmIdentityResult.None;

    public LlmResult<LlmProviderRequest> ToFormat(JsonObject request, LlmModelConfig model, string routeType)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(model);
        if (routeType == LlmRouteTypes.Preserve)
        {
            return LlmResults.Ok<LlmProviderRequest>(new LlmProviderRequest(request, null));
        }

        if (routeType is not (LlmRouteTypes.Chat or LlmRouteTypes.Completions))
        {
            return LlmResults.Fail<LlmProviderRequest>(string.Concat("no transformer for ", model.Provider, "://", routeType));
        }

        LlmConfigDefaults.Merge(request, model.Options);
        if (model.Name is { } name)
        {
            request["model"] = name;
        }

        if (!LuaJson.IsTruthy(request, "stream"))
        {
            request["stream"] = false;
        }

        request.Remove("top_k");
        return LlmResults.Ok<LlmProviderRequest>(new LlmProviderRequest(request, JsonContentType));
    }

    public LlmResult<string> FromFormat(string response, LlmModelConfig model, string routeType)
    {
        ArgumentNullException.ThrowIfNull(model);
        return OpenAiResponses.Check(response, model.Provider, routeType);
    }

    public LlmStreamFrame FromStreamEvent(SseEvent streamEvent, LlmModelConfig model, string routeType)
    {
        ArgumentNullException.ThrowIfNull(streamEvent);
        return new LlmStreamFrame(streamEvent.Data);
    }

    public string? PreRequest(LlmRequestContext context, JsonObject request)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Plugin.ServiceRequest.SetHeader(AcceptEncodingHeader, AcceptEncodingValue);
        return null;
    }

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

    public void PostRequest(PluginContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Response.ClearHeader(SetCookieHeader);
    }

    public ValueTask<LlmSubrequestResult> SubrequestAsync(LlmSubrequest request, CancellationToken cancellationToken) =>
        new OpenAiSubrequest(services.Http, Provider).SendAsync(request, cancellationToken);
}
