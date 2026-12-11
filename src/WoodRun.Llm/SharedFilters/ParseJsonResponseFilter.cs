using System.Text;
using WoodRun.Llm.Analytics;
using WoodRun.Llm.Filters;
using WoodRun.Llm.Streaming;
using WoodRun.Pdk.Context;

namespace WoodRun.Llm.SharedFilters;

public sealed class ParseJsonResponseFilter : IAiResponseFilter
{
    public const string FilterName = "parse-json-response";

    private const string ContentEncodingHeader = "Content-Encoding";
    private const string GzipEncoding = "gzip";

    public static ParseJsonResponseFilter Instance { get; } = new();

    public string Name => FilterName;

    public AiStage Stage => AiStage.ResponseIntrospection;

    public AiFilterResult Run(AiFilterContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var state = context.State;
        state.Metrics.RecordRequestEnd();
        if (state.ResponseBody is not null || state.StreamMode == true || context.Plugin.Response.Source != ResponseSource.Service)
        {
            return AiFilterResult.Ok;
        }

        var body = context.Plugin.ServiceResponse.GetRawBody();
        if (body is not null && context.Plugin.ServiceResponse.GetHeader(ContentEncodingHeader) == GzipEncoding)
        {
            body = LlmGzip.TryInflate(body, out var inflated) ? inflated : null;
        }

        if (body is null)
        {
            return AiFilterResult.Ok;
        }

        state.SetResponseBody(body, FilterName);
        RecordUsage(context, body);
        return AiFilterResult.Ok;
    }

    private static void RecordUsage(AiFilterContext context, byte[] body)
    {
        var metrics = context.State.Metrics;
        if (context.State.FormatAdapter is { } adapter)
        {
            var metadata = adapter.ExtractMetadata(Encoding.UTF8.GetString(body));
            if (!metadata.IsSuccess)
            {
                AiLog.Information(context.Services.Logger, "failed to parse native response format for analytics: " + metadata.Error);
                return;
            }

            metrics.Set(AiMetric.PromptTokens, metadata.Value!.PromptTokens);
            metrics.Set(AiMetric.CompletionTokens, metadata.Value.CompletionTokens);
            return;
        }

        var parsed = ResponseUsage.TryParse(body, out var error);
        if (error is not null)
        {
            AiLog.Information(context.Services.Logger, "failed to decode response body for usage introspection: " + error);
        }

        ResponseUsage.Record(metrics, parsed);
    }
}
