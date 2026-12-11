using System.Text.Json.Nodes;
using WoodRun.Llm.Requests;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Streaming;
using WoodRun.Pdk.Context;

namespace WoodRun.Llm.Drivers.Huggingface;

public sealed class HuggingfaceDriver(LlmDriverServices services) : ILlmDriver
{
    public const string MissingEndpoint = "Could not parse the Hugging Face model endponit";

    private const string InvalidModel = "invalid model parameter";
    private const string InvalidPath = "path must start with /";
    private const int BadRequest = 400;
    private const int DefaultPort = 443;

    public string Provider => LlmProviders.Huggingface;

    public bool StreamingHasTokenCounts => false;

    public bool StreamTokenCountsAreTotals => false;

    public bool SupportsSystemRole(string? modelName) => true;

    public LlmIdentityResult CreateIdentity(LlmConfig config) => LlmIdentityResult.None;

    public LlmResult<LlmProviderRequest> ToFormat(JsonObject request, LlmModelConfig model, string routeType)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(model);
        if (routeType is not (LlmRouteTypes.Chat or LlmRouteTypes.Completions))
        {
            return LlmResults.Fail<LlmProviderRequest>(string.Concat("no transformer for ", model.Provider, "://", routeType));
        }

        LlmConfigDefaults.Merge(request, model.Options);
        return HuggingfaceRequests.ToHuggingface(routeType, request, model) is { } converted
            ? LlmResults.Ok(converted)
            : LlmResults.Fail<LlmProviderRequest>(string.Concat("error transforming to ", model.Provider, "://", routeType));
    }

    public LlmResult<string> FromFormat(string response, LlmModelConfig model, string routeType)
    {
        ArgumentNullException.ThrowIfNull(model);
        if (routeType is not (LlmRouteTypes.Chat or LlmRouteTypes.Completions))
        {
            return LlmResults.Fail<string>(string.Concat("no transformer available from format ", model.Provider, "://", routeType));
        }

        var converted = HuggingfaceResponses.FromHuggingface(response, model, routeType);
        return converted.IsSuccess
            ? converted
            : LlmResults.Fail<string>(string.Concat("transformation failed from type ", model.Provider, "://", routeType, ": ", converted.Error));
    }

    public LlmStreamFrame FromStreamEvent(SseEvent streamEvent, LlmModelConfig model, string routeType)
    {
        ArgumentNullException.ThrowIfNull(streamEvent);
        ArgumentNullException.ThrowIfNull(model);
        if (routeType is not (LlmRouteTypes.Chat or LlmRouteTypes.Completions))
        {
            return new LlmStreamFrame(null, string.Concat("no transformer available from format ", model.Provider, "://stream/", routeType));
        }

        var frame = HuggingfaceStream.FromEvent(streamEvent, model, routeType);
        return frame.Error is { } error
            ? new LlmStreamFrame(null, string.Concat("transformation failed from type ", model.Provider, "://stream/", routeType, ": ", error))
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

        var plugin = context.Plugin;
        if (HuggingfaceEndpoint.Url(context.Config.RouteType, context.Model) is not { } endpoint)
        {
            plugin.Response.Exit(BadRequest, MissingEndpoint);
            return ValueTask.FromResult<string?>(null);
        }

        if (ApplyTarget(plugin, LlmUrl.Parse(endpoint)) is { } targetError)
        {
            return ValueTask.FromResult<string?>(targetError);
        }

        if (context.Config.Auth is { HeaderName: { } headerName, HeaderValue: { } headerValue })
        {
            plugin.ServiceRequest.SetHeader(headerName, headerValue);
        }

        return ValueTask.FromResult<string?>(null);
    }

    public void PostRequest(PluginContext context)
    {
    }

    public ValueTask<LlmSubrequestResult> SubrequestAsync(LlmSubrequest request, CancellationToken cancellationToken) =>
        HuggingfaceSubrequest.SendAsync(services.Http, request, cancellationToken);

    private static string? ApplyTarget(PluginContext plugin, LlmUrl url)
    {
        if (url.Path is { } path)
        {
            if (!path.StartsWith('/'))
            {
                return InvalidPath;
            }

            plugin.ServiceRequest.SetPath(path);
        }

        plugin.ServiceRequest.SetScheme(url.Scheme);
        plugin.ServiceRequest.SetTarget(url.Host, url.Port ?? DefaultPort);
        return null;
    }
}
