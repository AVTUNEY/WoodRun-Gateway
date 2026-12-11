using System.Text.Json.Nodes;
using WoodRun.Llm.Adapters;
using WoodRun.Llm.Filters;
using WoodRun.Llm.Requests;
using WoodRun.Llm.Schemas;

namespace WoodRun.Llm.SharedFilters;

public sealed class ParseRequestFilter : IAiRequestFilter
{
    public const string FilterName = "parse-request";

    private const string DefaultContentType = "application/json";
    private const string MultipartContentType = "multipart/form-data";
    private const string MissingTable = "value type mismatch in namespace: parse-request key: request_body_table, expecting table, got nil";

    public static ParseRequestFilter Instance { get; } = new();

    public string Name => FilterName;

    public AiStage Stage => AiStage.RequestIntrospection;

    public async ValueTask<AiFilterResult> RunAsync(AiFilterContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var state = context.State;
        var request = context.Plugin.Request;
        state.AcceptGzip ??= AcceptEncoding.AcceptsGzip(request.GetHeader("Accept-Encoding"));
        var contentType = request.GetHeader("Content-Type") ?? DefaultContentType;
        var raw = await request.GetRawBodyAsync(context.Plugin.Http.RequestAborted);
        state.RawRequestBody = raw;
        var body = await AiRequestBodies.ParseAsync(contentType, raw, context.Config.MaxRequestBodySize);
        if (body is null)
        {
            if (!contentType.Contains(MultipartContentType, StringComparison.Ordinal))
            {
                return AiFilterResult.Ok;
            }

            state.MultipartRequest = true;
            return AiFilterResult.Fail(MissingTable);
        }

        var adapted = Adapt(context, body);
        if (!adapted.IsSuccess)
        {
            return AiFilterResult.Fail(adapted.Error!);
        }

        body = adapted.Value!;
        state.ParsedRequestBody = body;
        state.SetRequestBody(body, FilterName);
        state.RequestModel = new LlmModelConfig
        {
            Provider = state.FormatAdapter?.FormatId ?? LlmProviders.Unspecified,
            Name = LuaJson.AsString(body["model"]),
        };
        state.StreamMode = LuaJson.IsTruthy(body, "stream");
        state.Metrics.RecordRequestStart();
        return AiFilterResult.Ok;
    }

    private static LlmResult<JsonObject> Adapt(AiFilterContext context, JsonObject body)
    {
        var format = context.Config.LlmFormat;
        if (format is null or LlmFormatAdapterRegistry.OpenAiFormat)
        {
            return LlmResults.Ok(body);
        }

        var state = context.State;
        if (state.FormatAdapter is { } previous)
        {
            if (previous.FormatId == format)
            {
                return LlmResults.Ok(body);
            }

            AiLog.Warning(context.Services.Logger, string.Concat("llm format changed from ", previous.FormatId, " (", state.FormatAdapterSource, ") to ", format, ", this is not supported"));
        }

        if (context.Services.Adapters.Find(format) is not { } adapter)
        {
            return LlmResults.Fail<JsonObject>(LlmFormatAdapterRegistry.MissingAdapter(format));
        }

        state.SetFormatAdapter(adapter, FilterName);
        return LlmResults.Ok(adapter.ToOpenAiRequest(body, context.Plugin));
    }
}
