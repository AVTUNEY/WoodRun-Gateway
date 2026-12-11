using System.Text.Json.Nodes;
using WoodRun.Llm.Drivers.Ollama;
using WoodRun.Llm.Drivers.OpenAi;
using WoodRun.Llm.Requests;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Streaming;
using WoodRun.Pdk.Context;

namespace WoodRun.Llm.Drivers.Mistral;

public sealed class MistralDriver(LlmDriverServices services) : ILlmDriver
{
    public const string OpenAiFormat = "openai";
    public const string OllamaFormatName = "ollama";

    private const string InvalidModel = "invalid model parameter";
    private const string MissingFormat = "nil";
    private const string MissingVersion = "nil";
    private const string SetCookieHeader = "Set-Cookie";

    private readonly OpenAiDriver _openAi = new(services);

    public string Provider => LlmProviders.Mistral;

    public bool StreamingHasTokenCounts => false;

    public bool StreamTokenCountsAreTotals => false;

    public bool SupportsSystemRole(string? modelName) => true;

    public LlmIdentityResult CreateIdentity(LlmConfig config) => LlmIdentityResult.None;

    public LlmResult<LlmProviderRequest> ToFormat(JsonObject request, LlmModelConfig model, string routeType)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(model);
        var format = model.Options?.MistralFormat;
        if (format == OpenAiFormat)
        {
            return _openAi.ToFormat(request, model, routeType);
        }

        if (format != OllamaFormatName || routeType is not (LlmRouteTypes.Chat or LlmRouteTypes.Completions))
        {
            return LlmResults.Fail<LlmProviderRequest>(string.Concat("no transformer available to format ", model.Provider, "://", routeType, "/", format ?? MissingFormat));
        }

        LlmConfigDefaults.Merge(request, model.Options);
        return OllamaFormat.ToOllama(request, model);
    }

    public LlmResult<string> FromFormat(string response, LlmModelConfig model, string routeType)
    {
        ArgumentNullException.ThrowIfNull(model);
        var format = model.Options?.MistralFormat;
        if (format == OpenAiFormat)
        {
            return _openAi.FromFormat(response, model, routeType);
        }

        if (format != OllamaFormatName || routeType is not (LlmRouteTypes.Chat or LlmRouteTypes.Completions))
        {
            return LlmResults.Fail<string>(string.Concat("no transformer available from format ", model.Provider, "://", routeType, "/", format ?? MissingFormat));
        }

        var converted = OllamaFormat.FromOllama(response, model, routeType);
        return converted.IsSuccess
            ? converted
            : LlmResults.Fail<string>(string.Concat("transformation failed from type ", model.Provider, "://", routeType, "/", MissingVersion, ": ", converted.Error));
    }

    public LlmStreamFrame FromStreamEvent(SseEvent streamEvent, LlmModelConfig model, string routeType)
    {
        ArgumentNullException.ThrowIfNull(model);
        return model.Options?.MistralFormat switch
        {
            OpenAiFormat => _openAi.FromStreamEvent(streamEvent, model, routeType),
            OllamaFormatName when routeType is LlmRouteTypes.Chat or LlmRouteTypes.Completions => OllamaFormat.FromOllamaStream(streamEvent, routeType),
            var format => new LlmStreamFrame(null, string.Concat("no transformer available from format ", model.Provider, "://stream/", routeType, "/", format ?? MissingFormat)),
        };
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

    public void PostRequest(PluginContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Response.ClearHeader(SetCookieHeader);
    }

    public ValueTask<LlmSubrequestResult> SubrequestAsync(LlmSubrequest request, CancellationToken cancellationToken) =>
        LlmUpstreamUrlSubrequest.SendAsync(services.Http, request, cancellationToken);
}
