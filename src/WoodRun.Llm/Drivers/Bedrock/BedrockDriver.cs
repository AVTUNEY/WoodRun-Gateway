using System.Text.Json.Nodes;
using WoodRun.Llm.Requests;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Streaming;
using WoodRun.Pdk.Aws;
using WoodRun.Pdk.Context;

namespace WoodRun.Llm.Drivers.Bedrock;

public sealed class BedrockDriver(LlmDriverServices services, AwsEnvironment? environment = null) : ILlmDriver
{
    private const string JsonContentType = "application/json";
    private const string InvalidModel = "invalid model parameter";
    private const string MissingIdentity = "AWS identity is not available";
    private const string SetCookieHeader = "Set-Cookie";
    private const string AcceptEncodingHeader = "Accept-Encoding";
    private const string AcceptEncodingValue = "gzip, identity";

    private readonly BedrockIdentities _identities = new(environment ?? AwsEnvironment.Process, services.Time);

    public string Provider => LlmProviders.Bedrock;

    public bool StreamingHasTokenCounts => true;

    public bool StreamTokenCountsAreTotals => false;

    public bool SupportsSystemRole(string? modelName) => !BedrockSystemRoles.IsUnsupported(modelName);

    public LlmIdentityResult CreateIdentity(LlmConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return _identities.Create(config);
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
        var converted = BedrockRequests.ToConverse(request, model);
        return converted.IsSuccess
            ? LlmResults.Ok(new LlmProviderRequest(converted.Value!, JsonContentType))
            : LlmResults.Fail<LlmProviderRequest>(string.Concat("error transforming to ", model.Provider, "://", routeType, ": ", converted.Error));
    }

    public LlmResult<string> FromFormat(string response, LlmModelConfig model, string routeType)
    {
        ArgumentNullException.ThrowIfNull(model);
        if (routeType != LlmRouteTypes.Chat)
        {
            return LlmResults.Fail<string>(string.Concat("no transformer available from format ", model.Provider, "://", routeType));
        }

        var converted = BedrockResponses.FromConverse(response, model);
        return converted.IsSuccess
            ? converted
            : LlmResults.Fail<string>(string.Concat("transformation failed from type ", model.Provider, "://", routeType, ": ", converted.Error));
    }

    public LlmStreamFrame FromStreamEvent(SseEvent streamEvent, LlmModelConfig model, string routeType)
    {
        ArgumentNullException.ThrowIfNull(streamEvent);
        ArgumentNullException.ThrowIfNull(model);
        return routeType == LlmRouteTypes.Chat
            ? BedrockStreamEvents.Convert(streamEvent, model)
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

        if (context.Identity is not BedrockIdentity identity)
        {
            return MissingIdentity;
        }

        var operation = context.StreamMode ? BedrockUpstream.ConverseStream : BedrockUpstream.Converse;
        var url = BedrockUpstream.Url(context.Config, context.Model, identity.Region, operation);
        if (url is null || BedrockUpstream.Method(context.Config) is not { } method)
        {
            return "no bedrock operation for route type " + context.Config.RouteType;
        }

        var parsed = LlmUrl.Parse(url);
        parsed = context.Model.Options?.UpstreamPath is { } upstreamPath ? parsed with { Path = upstreamPath } : parsed;
        parsed = LlmUpstreamTarget.OverrideForPreserve(context, parsed with { Path = string.Concat("/", (parsed.Path ?? "/").TrimStart('/')) });
        LlmUpstreamTarget.Apply(context, parsed);
        var signed = await BedrockSigner.SignAsync(identity, method, parsed, context.UpstreamBody.ToArray(), services.Time, context.Plugin.Http.RequestAborted);
        if (!signed.IsSuccess)
        {
            return signed.Error;
        }

        foreach (var (name, value) in signed.Value!)
        {
            context.Plugin.ServiceRequest.SetHeader(name, value);
        }

        return null;
    }

    public void PostRequest(PluginContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Response.ClearHeader(SetCookieHeader);
    }

    public ValueTask<LlmSubrequestResult> SubrequestAsync(LlmSubrequest request, CancellationToken cancellationToken) =>
        new BedrockSubrequest(services.Http, services.Time).SendAsync(request, cancellationToken);
}
