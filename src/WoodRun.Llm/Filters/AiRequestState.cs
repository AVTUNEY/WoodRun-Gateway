using System.Text;
using System.Text.Json.Nodes;
using WoodRun.Llm.Adapters;
using WoodRun.Llm.Analytics;
using WoodRun.Llm.Drivers;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Streaming;
using WoodRun.Pdk.Context;

namespace WoodRun.Llm.Filters;

public sealed class AiRequestState(TimeProvider time)
{
    public const string SharedKey = "ai_request_state";

    public HashSet<string> ExecutedFilters { get; } = new(StringComparer.Ordinal);

    public AiMetrics Metrics { get; } = new(time);

    public LlmFrameParser FrameParser => field ??= new LlmFrameParser();

    public LlmStreamState StreamState => field ??= new LlmStreamState();

    public bool? AcceptGzip { get; set; }

    public bool? StreamMode { get; set; }

    public bool? PreserveMode { get; set; }

    public JsonObject? RequestBody { get; private set; }

    public string RequestBodySource { get; private set; } = "none";

    public byte[]? ResponseBody { get; private set; }

    public string? ResponseBodySource { get; private set; }

    public StringBuilder? SseBodyBuffer { get; private set; }

    public string? SseBodyBufferSource { get; private set; }

    public bool ResponseBodySent { get; private set; }

    public string? ResponseBodySentSource { get; private set; }

    public ILlmFormatAdapter? FormatAdapter { get; private set; }

    public string? FormatAdapterSource { get; private set; }

    public string? LastSentResponseSource { get; set; }

    public bool ResponseEnded { get; set; }

    public bool MultipartRequest { get; set; }

    public JsonObject? ParsedRequestBody { get; set; }

    public LlmModelConfig? RequestModel { get; set; }

    public byte[]? RawRequestBody { get; set; }

    public LlmModelConfig? Model { get; set; }

    public string? RouteType { get; set; }

    public byte[]? UpstreamBody { get; set; }

    public string? StreamContentType { get; set; }

    public List<SseEvent>? CurrentEvents { get; set; }

    public bool RequestTransformed { get; set; }

    public bool ResponseTransformed { get; set; }

    public JsonObject? ExtraMeta { get; set; }

    public Dictionary<string, LlmCallAnalytics> CallAnalytics { get; } = new(StringComparer.Ordinal);

    public LlmModelConfig ModelInUse => Model ?? RequestModel ?? LlmModelConfig.Unspecified;

    public static AiRequestState For(PluginContext context, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.Shared.TryGetValue(SharedKey, out var existing) && existing is AiRequestState state)
        {
            return state;
        }

        var created = new AiRequestState(time);
        context.Shared[SharedKey] = created;
        return created;
    }

    public void SetRequestBody(JsonObject? body, string source)
    {
        RequestBody = body;
        RequestBodySource = source;
    }

    public void SetResponseBody(byte[]? body, string source)
    {
        ResponseBody = body;
        ResponseBodySource = source;
    }

    public void SetSseBodyBuffer(StringBuilder buffer, string source)
    {
        SseBodyBuffer = buffer;
        SseBodyBufferSource = source;
    }

    public void MarkResponseBodySent(string source)
    {
        ResponseBodySent = true;
        ResponseBodySentSource = source;
    }

    public void SetFormatAdapter(ILlmFormatAdapter adapter, string source)
    {
        FormatAdapter = adapter;
        FormatAdapterSource = source;
    }
}
