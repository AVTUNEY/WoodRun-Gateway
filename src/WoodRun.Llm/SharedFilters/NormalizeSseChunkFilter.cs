using System.Text;
using WoodRun.Llm.Filters;
using WoodRun.Llm.Streaming;
using WoodRun.Pdk.Context;

namespace WoodRun.Llm.SharedFilters;

public sealed class NormalizeSseChunkFilter : IAiResponseFilter
{
    public const string FilterName = "normalize-sse-chunk";

    private const int Success = 200;

    private static readonly byte[] _unsupportedResponse = """data: {"error": true, "message": "empty or unsupported transformer response"}"""u8.ToArray();

    public static NormalizeSseChunkFilter Instance { get; } = new();

    public string Name => FilterName;

    public AiStage Stage => AiStage.Streaming;

    public AiFilterResult Run(AiFilterContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var state = context.State;
        if (context.Plugin.Response.Source != ResponseSource.Service || context.Plugin.ServiceResponse.Status != Success
            || state.RequestTransformed || state.ResponseTransformed || state.PreserveMode == true
            || context.Chunk is not { } chunk || context.Config.Llm is not { } llm)
        {
            return AiFilterResult.Ok;
        }

        if (!chunk.Data.IsEmpty && state.CurrentEvents is null)
        {
            chunk.Data = state.AcceptGzip == true ? LlmGzip.Deflate(_unsupportedResponse) : _unsupportedResponse;
            chunk.EndsResponse = true;
            return AiFilterResult.Ok;
        }

        if (state.CurrentEvents is not { } events)
        {
            return AiFilterResult.Ok;
        }

        var normalizer = new SseChunkNormalizer(context, llm);
        var frame = normalizer.Normalize(events);
        if (context.Config.LlmFormat == Adapters.LlmFormatAdapterRegistry.OpenAiFormat)
        {
            chunk.Data = Encoding.UTF8.GetBytes(frame);
        }

        if (chunk.IsLast)
        {
            SseStreamCompletion.Complete(context, llm, normalizer.FinishReason, normalizer.HasFinishReason);
            chunk.Data = ReadOnlyMemory<byte>.Empty;
        }

        return AiFilterResult.Ok;
    }
}
