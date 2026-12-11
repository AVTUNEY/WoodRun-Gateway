using System.Text.Json.Nodes;
using WoodRun.Llm.Requests;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Streaming;
using WoodRun.Pdk.Context;

namespace WoodRun.Llm.Drivers.Gemini;

public sealed class GeminiDriver(LlmDriverServices services, Func<string, string?>? environment = null) : ILlmDriver
{
    public const string ServiceAccountVariable = "GCP_SERVICE_ACCOUNT";

    private const string JsonContentType = "application/json";
    private const string InvalidModel = "invalid model parameter";
    private const string GcpAuthenticationFailed = "cloud-authentication with GCP failed";
    private const string SetCookieHeader = "Set-Cookie";
    private const string AcceptEncodingHeader = "Accept-Encoding";
    private const string AcceptEncodingValue = "identity";
    private const string AuthorizationHeader = "Authorization";

    private readonly Func<string, string?> _environment = environment ?? Environment.GetEnvironmentVariable;

    public string Provider => LlmProviders.Gemini;

    public bool StreamingHasTokenCounts => true;

    public bool StreamTokenCountsAreTotals => true;

    public bool SupportsSystemRole(string? modelName) => true;

    public LlmIdentityResult CreateIdentity(LlmConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (config.Auth is not { GcpUseServiceAccount: true } auth)
        {
            return LlmIdentityResult.None;
        }

        var json = auth.GcpServiceAccountJson ?? _environment(ServiceAccountVariable);
        var account = json is null ? LlmResults.Fail<GcpServiceAccount>(GcpAuthenticationFailed) : GcpServiceAccount.Parse(json);
        return account.IsSuccess
            ? new LlmIdentityResult(new GeminiIdentity(account.Value!, services.Http, services.Time), null)
            : new LlmIdentityResult(null, GcpAuthenticationFailed);
    }

    public LlmResult<LlmProviderRequest> ToFormat(JsonObject request, LlmModelConfig model, string routeType)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(model);
        if (routeType == LlmRouteTypes.Preserve)
        {
            return LlmResults.Ok(new LlmProviderRequest(request, null));
        }

        if (routeType != LlmRouteTypes.Chat)
        {
            return LlmResults.Fail<LlmProviderRequest>(string.Concat("no transformer for ", model.Provider, "://", routeType));
        }

        LlmConfigDefaults.Merge(request, model.Options);
        var converted = GeminiRequests.ToGemini(request, model.Name);
        return converted.IsSuccess
            ? LlmResults.Ok(new LlmProviderRequest(converted.Value!, JsonContentType))
            : LlmResults.Fail<LlmProviderRequest>(string.Concat("error transforming to ", model.Provider, "://", routeType, ": ", converted.Error));
    }

    public LlmResult<string> FromFormat(string response, LlmModelConfig model, string routeType) =>
        FromFormat(response, model, routeType, new HashSet<string>());

    public LlmResult<string> FromFormat(string response, LlmModelConfig model, string routeType, IReadOnlySet<string> executedFilters)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(executedFilters);
        if (routeType != LlmRouteTypes.Chat)
        {
            return LlmResults.Fail<string>(string.Concat("no transformer available from format ", model.Provider, "://", routeType));
        }

        var converted = GeminiResponses.FromGemini(response, model, executedFilters);
        return converted.IsSuccess
            ? converted
            : LlmResults.Fail<string>(string.Concat("transformation failed from type ", model.Provider, "://", routeType, ": ", converted.Error));
    }

    public LlmStreamFrame FromStreamEvent(SseEvent streamEvent, LlmModelConfig model, string routeType)
    {
        ArgumentNullException.ThrowIfNull(streamEvent);
        ArgumentNullException.ThrowIfNull(model);
        return routeType == LlmRouteTypes.Chat
            ? GeminiStreamEvents.Convert(streamEvent, model)
            : new LlmStreamFrame(null, string.Concat("no transformer available from format ", model.Provider, "://stream/", routeType));
    }

    public string? PreRequest(LlmRequestContext context, JsonObject request)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Plugin.ServiceRequest.SetHeader(AcceptEncodingHeader, AcceptEncodingValue);
        return null;
    }

    public async ValueTask<string?> ConfigureRequestAsync(LlmRequestContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.Model.Provider != Provider)
        {
            return InvalidModel;
        }

        var operation = context.StreamMode ? GeminiUpstream.StreamGenerateContent : GeminiUpstream.GenerateContent;
        if (GeminiUpstream.Url(context.Config, context.Model, operation) is not { } url)
        {
            return "no gemini operation for route type " + context.Config.RouteType;
        }

        var parsed = LlmUrl.Parse(url);
        parsed = context.Model.Options?.UpstreamPath is { } upstreamPath ? parsed with { Path = upstreamPath } : parsed;
        LlmUpstreamTarget.Apply(context, LlmUpstreamTarget.OverrideForPreserve(context, parsed));
        LlmAuthInjection.ApplyHeaderAndQuery(context.Plugin, context.Config.Auth);
        if (context.Identity is not GeminiIdentity identity)
        {
            return null;
        }

        var token = await identity.TokenAsync(context.Plugin.Http.RequestAborted);
        if (!token.IsSuccess)
        {
            return token.Error;
        }

        context.Plugin.ServiceRequest.SetHeader(AuthorizationHeader, "Bearer " + token.Value);
        return null;
    }

    public void PostRequest(PluginContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Response.ClearHeader(SetCookieHeader);
    }

    public ValueTask<LlmSubrequestResult> SubrequestAsync(LlmSubrequest request, CancellationToken cancellationToken) =>
        new GeminiSubrequest(services.Http).SendAsync(request, cancellationToken);
}
