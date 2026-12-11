using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using WoodRun.Llm.Drivers.OpenAi;
using WoodRun.Llm.Filters;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Streaming;
using WoodRun.Pdk.Context;

namespace WoodRun.Llm.Drivers.Azure;

public sealed class AzureDriver : ILlmDriver
{
    public const string AuthenticationFailed = "failed to authenticate with Azure OpenAI";

    private const string InvalidModel = "invalid model parameter";
    private const string SetCookieHeader = "Set-Cookie";
    private const string AcceptEncodingHeader = "Accept-Encoding";
    private const string AcceptEncodingValue = "gzip, identity";
    private const string AuthorizationHeader = "Authorization";
    private const string BearerPrefix = "Bearer ";
    private const string LoggerCategory = "WoodRun.Llm";
    private const int InternalError = 500;

    private readonly LlmDriverServices _services;
    private readonly AzureIdentityOptions _identityOptions;
    private readonly OpenAiDriver _openAi;
    private readonly ILogger _logger;

    public AzureDriver(LlmDriverServices services)
        : this(services, AzureIdentityOptions.Default)
    {
    }

    internal AzureDriver(LlmDriverServices services, AzureIdentityOptions identityOptions)
    {
        ArgumentNullException.ThrowIfNull(services);
        _services = services;
        _identityOptions = identityOptions;
        _openAi = new OpenAiDriver(services);
        _logger = services.LoggerFactory.CreateLogger(LoggerCategory);
    }

    public string Provider => LlmProviders.Azure;

    public bool StreamingHasTokenCounts => false;

    public bool StreamTokenCountsAreTotals => false;

    public bool SupportsSystemRole(string? modelName) => true;

    public LlmIdentityResult CreateIdentity(LlmConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (config.Auth is not { AzureUseManagedIdentity: true } auth)
        {
            return LlmIdentityResult.None;
        }

        var environment = _identityOptions.ReadEnvironment;
        var credentials = new AzureCredentials(
            auth.AzureClientId ?? environment(AzureIdentityOptions.ClientIdVariable),
            auth.AzureClientSecret ?? environment(AzureIdentityOptions.ClientSecretVariable),
            auth.AzureTenantId ?? environment(AzureIdentityOptions.TenantIdVariable));
        var client = new AzureTokenClient(_services.Http, _identityOptions, _services.Time);
        return new LlmIdentityResult(new AzureManagedIdentity(credentials, client, _identityOptions, _services.Time), null);
    }

    public LlmResult<LlmProviderRequest> ToFormat(JsonObject request, LlmModelConfig model, string routeType) =>
        _openAi.ToFormat(request, model, routeType);

    public LlmResult<string> FromFormat(string response, LlmModelConfig model, string routeType) =>
        _openAi.FromFormat(response, model, routeType);

    public LlmStreamFrame FromStreamEvent(SseEvent streamEvent, LlmModelConfig model, string routeType) =>
        _openAi.FromStreamEvent(streamEvent, model, routeType);

    public string? PreRequest(LlmRequestContext context, JsonObject request)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.Model.Provider != Provider)
        {
            return InvalidModel;
        }

        context.Plugin.ServiceRequest.SetHeader(AcceptEncodingHeader, AcceptEncodingValue);
        if (context.Config.Logging.LogStatistics)
        {
            AiRequestState.For(context.Plugin, _services.Time).ExtraMeta = ExtraMeta(context.Model.Options);
        }

        return null;
    }

    public ValueTask<string?> ConfigureRequestAsync(LlmRequestContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.Model.Provider != Provider)
        {
            return ValueTask.FromResult<string?>(InvalidModel);
        }

        LlmUpstreamTarget.Apply(context, LlmUpstreamTarget.OverrideForPreserve(context, AzureUpstream.Resolve(context)));
        LlmAuthInjection.ApplyHeader(context.Plugin, context.Config.Auth);
        AzureUpstream.ApplyQuery(context);
        return context.Identity is AzureManagedIdentity identity
            ? AuthorizeAsync(context.Plugin, identity)
            : ValueTask.FromResult<string?>(null);
    }

    public void PostRequest(PluginContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Response.ClearHeader(SetCookieHeader);
    }

    public async ValueTask<LlmSubrequestResult> SubrequestAsync(LlmSubrequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Identity is not AzureManagedIdentity identity)
        {
            return await LlmUpstreamUrlSubrequest.SendAsync(_services.Http, AzureUpstream.SubrequestUrl(request.Config), request, cancellationToken);
        }

        var token = await identity.GetTokenAsync(cancellationToken);
        if (token.Value is not { } accessToken)
        {
            return new LlmSubrequestResult(null, 0, string.Concat(AuthenticationFailed, ": ", token.Error));
        }

        var authorized = request with { Config = request.Config with { Auth = BearerAuth(request.Config.Auth, accessToken.Value) } };
        return await LlmUpstreamUrlSubrequest.SendAsync(_services.Http, AzureUpstream.SubrequestUrl(request.Config), authorized, cancellationToken);
    }

    private async ValueTask<string?> AuthorizeAsync(PluginContext plugin, AzureManagedIdentity identity)
    {
        var token = await identity.GetTokenAsync(plugin.Http.RequestAborted);
        if (token.Value is not { } accessToken)
        {
            AiLog.Error(_logger, string.Concat(AuthenticationFailed, ": ", token.Error));
            plugin.Response.ExitJson(InternalError, AiExit.ErrorBody(AuthenticationFailed));
            return null;
        }

        plugin.ServiceRequest.SetHeader(AuthorizationHeader, BearerPrefix + accessToken.Value);
        return null;
    }

    private static LlmAuthConfig BearerAuth(LlmAuthConfig? auth, string token) =>
        (auth ?? new LlmAuthConfig()) with { HeaderName = AuthorizationHeader, HeaderValue = BearerPrefix + token };

    private static JsonObject ExtraMeta(LlmModelOptions? options)
    {
        var meta = new JsonObject();
        AddWhenPresent(meta, "azure_instance_id", options?.AzureInstance);
        AddWhenPresent(meta, "azure_deployment_id", options?.AzureDeploymentId);
        AddWhenPresent(meta, "azure_api_version", options?.AzureApiVersion);
        return meta;
    }

    private static void AddWhenPresent(JsonObject meta, string key, string? value)
    {
        if (value is not null)
        {
            meta[key] = value;
        }
    }
}
