using System.Text;
using System.Text.Json.Nodes;
using WoodRun.Llm.Analytics;
using WoodRun.Llm.Filters;
using WoodRun.Llm.Schemas;

namespace WoodRun.Llm.SharedFilters;

public sealed class SerializeAnalyticsFilter : IAiResponseFilter
{
    public const string FilterName = "serialize-analytics";

    public static SerializeAnalyticsFilter Instance { get; } = new();

    public string Name => FilterName;

    public AiStage Stage => AiStage.ResponsePreProcessing;

    public AiFilterResult Run(AiFilterContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.Config.Llm is not { Logging.LogStatistics: true } llm)
        {
            return AiFilterResult.Ok;
        }

        var state = context.State;
        var model = state.ModelInUse;
        var requestModel = model.Name ?? LlmProviders.Unspecified;
        var responseModel = ResponseModel(context);
        if (!responseModel.IsSuccess)
        {
            return AiFilterResult.Fail(responseModel.Error!);
        }

        var plugin = context.Plugin;
        plugin.SetSerializeValue(LlmLogKeys.Key(LlmLogKeys.ProxyNamespace, LlmLogKeys.Meta), Meta(context, model.Provider, requestModel, responseModel.Value ?? JsonValue.Create(requestModel)));
        plugin.SetSerializeValue(LlmLogKeys.Key(LlmLogKeys.ProxyNamespace, LlmLogKeys.Usage), Usage(state.Metrics));
        if (llm.Logging.LogPayloads)
        {
            plugin.SetSerializeValue(LlmLogKeys.Key(LlmLogKeys.ProxyNamespace, LlmLogKeys.Payload, LlmLogKeys.Request), Text(state.UpstreamBody ?? state.RawRequestBody));
            plugin.SetSerializeValue(LlmLogKeys.Key(LlmLogKeys.ProxyNamespace, LlmLogKeys.Payload, LlmLogKeys.Response), Text(state.ResponseBody));
        }

        return AiFilterResult.Ok;
    }

    private static LlmResult<JsonNode?> ResponseModel(AiFilterContext context)
    {
        if (context.State.ResponseBody is not { } body)
        {
            return LlmResults.Ok<JsonNode?>(null);
        }

        if (context.State.FormatAdapter is { } adapter)
        {
            var extracted = adapter.ExtractResponseModel(Encoding.UTF8.GetString(body));
            if (extracted is null)
            {
                AiLog.Information(context.Services.Logger, "unable to extract model-used from response");
            }

            return LlmResults.Ok<JsonNode?>(extracted);
        }

        var parsed = ResponseUsage.TryParse(body, out var error);
        return error is null
            ? LlmResults.Ok((parsed as JsonObject)?["model"]?.DeepClone())
            : LlmResults.Fail<JsonNode?>(error);
    }

    private static JsonObject Meta(AiFilterContext context, string provider, string requestModel, JsonNode responseModel)
    {
        var meta = new JsonObject
        {
            [LlmLogKeys.PluginId] = context.Config.PluginId,
            [LlmLogKeys.ProviderName] = provider,
            [LlmLogKeys.RequestModel] = requestModel,
            [LlmLogKeys.ResponseModel] = responseModel,
            [LlmLogKeys.LlmLatency] = context.State.Metrics.Get(AiMetric.EndToEndLatency),
        };
        foreach (var (key, value) in context.State.ExtraMeta ?? [])
        {
            meta[key] = value?.DeepClone();
        }

        return meta;
    }

    private static JsonObject Usage(AiMetrics metrics) => new()
    {
        [LlmLogKeys.TimePerToken] = metrics.Get(AiMetric.TimePerOutputTokenLatency),
        [LlmLogKeys.PromptTokens] = metrics.Get(AiMetric.PromptTokens),
        [LlmLogKeys.CompletionTokens] = metrics.Get(AiMetric.CompletionTokens),
        [LlmLogKeys.TotalTokens] = metrics.Get(AiMetric.TotalTokens),
        [LlmLogKeys.Cost] = metrics.Get(AiMetric.UsageCost),
    };

    private static JsonValue? Text(byte[]? body) => body is null ? null : JsonValue.Create(Encoding.UTF8.GetString(body));
}
