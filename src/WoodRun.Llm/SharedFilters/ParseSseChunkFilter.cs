using WoodRun.Llm.Filters;
using WoodRun.Llm.Streaming;
using WoodRun.Pdk.Context;

namespace WoodRun.Llm.SharedFilters;

public sealed class ParseSseChunkFilter : IAiResponseFilter
{
    public const string FilterName = "parse-sse-chunk";

    private const int Success = 200;
    private const string ContentEncodingHeader = "Content-Encoding";
    private const string GzipEncoding = "gzip";

    public static ParseSseChunkFilter Instance { get; } = new();

    public string Name => FilterName;

    public AiStage Stage => AiStage.Streaming;

    public AiFilterResult Run(AiFilterContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.Plugin.Response.Source != ResponseSource.Service || context.Plugin.ServiceResponse.Status != Success
            || context.State.PreserveMode == true || context.Chunk is not { } chunk)
        {
            return AiFilterResult.Ok;
        }

        var contentType = context.State.StreamContentType is { } header ? LlmStreamContentTypes.MediaType(header) : null;
        if ((contentType is not null && !LlmStreamContentTypes.IsSupported(contentType)) || chunk.Data.IsEmpty)
        {
            return AiFilterResult.Ok;
        }

        var data = chunk.Data;
        if (!chunk.IsLast && context.Plugin.ServiceResponse.GetHeader(ContentEncodingHeader) == GzipEncoding)
        {
            data = LlmGzip.TryInflate(data.Span, out var inflated) ? inflated : ReadOnlyMemory<byte>.Empty;
        }

        var events = context.State.FrameParser.Parse(data.Span, contentType);
        if (!events.IsSuccess)
        {
            return AiFilterResult.Fail(events.Error!);
        }

        if (events.Value is { } parsed)
        {
            context.State.CurrentEvents = parsed;
        }

        return AiFilterResult.Ok;
    }
}
