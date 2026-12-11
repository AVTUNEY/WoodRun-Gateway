using System.Text.Json.Nodes;
using WoodRun.Llm.Drivers.Ollama;
using WoodRun.Llm.Drivers.OpenAi;
using WoodRun.Llm.Requests;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Streaming;
using WoodRun.Pdk.Context;

namespace WoodRun.Llm.Drivers.Llama2;

public sealed class Llama2Driver(LlmDriverServices services) : ILlmDriver
{
    public const string RawFormat = "raw";
    public const string OpenAiFormat = "openai";
    public const string OllamaFormatName = "ollama";

    private const string InvalidModel = "invalid model parameter";
    private const string MissingUpstreamUrl = "missing upstream_url";
    private const string MissingFormat = "nil";

    private readonly OpenAiDriver _openAi = new(services);

    public string Provider => LlmProviders.Llama2;

    public bool StreamingHasTokenCounts => true;

    public bool StreamTokenCountsAreTotals => false;

    public bool SupportsSystemRole(string? modelName) => true;

    public LlmIdentityResult CreateIdentity(LlmConfig config) => LlmIdentityResult.None;

    public LlmResult<LlmProviderRequest> ToFormat(JsonObject request, LlmModelConfig model, string routeType)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(model);
        var format = model.Options?.Llama2Format;
        if (format == OpenAiFormat)
        {
            return _openAi.ToFormat(request, model, routeType);
        }

        LlmConfigDefaults.Merge(request, model.Options);
        var supported = routeType is LlmRouteTypes.Chat or LlmRouteTypes.Completions;
        return (supported, format) switch
        {
            (true, RawFormat) => Llama2RawFormat.ToRaw(request),
            (true, OllamaFormatName) => OllamaFormat.ToOllama(request, model),
            _ => LlmResults.Fail<LlmProviderRequest>(string.Concat("error transforming to ", model.Provider, "://", routeType, "/", format ?? MissingFormat)),
        };
    }

    public LlmResult<string> FromFormat(string response, LlmModelConfig model, string routeType)
    {
        ArgumentNullException.ThrowIfNull(model);
        var format = model.Options?.Llama2Format;
        if (format == OpenAiFormat)
        {
            return _openAi.FromFormat(response, model, routeType);
        }

        if (format is not (RawFormat or OllamaFormatName) || routeType is not (LlmRouteTypes.Chat or LlmRouteTypes.Completions))
        {
            return LlmResults.Fail<string>(string.Concat("no transformer available from format ", model.Provider, "://", routeType, "/", format ?? MissingFormat));
        }

        var converted = format == RawFormat ? Llama2RawFormat.FromRaw(response, routeType) : OllamaFormat.FromOllama(response, model, routeType);
        return converted.IsSuccess
            ? converted
            : LlmResults.Fail<string>(string.Concat("transformation failed from type ", model.Provider, "://", routeType, ": ", converted.Error));
    }

    public LlmStreamFrame FromStreamEvent(SseEvent streamEvent, LlmModelConfig model, string routeType)
    {
        ArgumentNullException.ThrowIfNull(model);
        return model.Options?.Llama2Format switch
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

        if (context.Model.Options?.UpstreamUrl is not { } upstreamUrl)
        {
            return ValueTask.FromResult<string?>(MissingUpstreamUrl);
        }

        LlmUpstreamTarget.Apply(context, LlmUpstreamTarget.OverrideForPreserve(context, LlmUrl.Parse(upstreamUrl)));
        LlmAuthInjection.ApplyHeaderAndQuery(context.Plugin, context.Config.Auth);
        return ValueTask.FromResult<string?>(null);
    }

    public void PostRequest(PluginContext context)
    {
    }

    public ValueTask<LlmSubrequestResult> SubrequestAsync(LlmSubrequest request, CancellationToken cancellationToken) =>
        LlmUpstreamUrlSubrequest.SendAsync(services.Http, request, cancellationToken);
}
