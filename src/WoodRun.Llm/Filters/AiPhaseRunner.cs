using Microsoft.Extensions.Logging;
using WoodRun.Llm.Drivers;
using WoodRun.Llm.Streaming;
using WoodRun.Pdk.Context;

namespace WoodRun.Llm.Filters;

public sealed class AiPhaseRunner(AiPipeline pipeline, AiPluginConfig config, LlmServices services, LlmIdentityResult identity)
{
    private const int InternalError = 500;

    public AiPipeline Pipeline { get; } = pipeline;

    public async ValueTask AccessAsync(PluginContext context)
    {
        var filterContext = Context(context, null);
        await RunRequestStageAsync(filterContext, AiStage.RequestIntrospection);
        await RunRequestStageAsync(filterContext, AiStage.RequestTransformation);
    }

    public void HeaderFilter(PluginContext context)
    {
        var filterContext = Context(context, null);
        RunStage(filterContext, AiStage.RequestPostProcessing, exitOnFailure: true);
        RunStage(filterContext, AiStage.ResponseIntrospection, exitOnFailure: true);
        RunStage(filterContext, AiStage.ResponseTransformation, exitOnFailure: true);
    }

    public ReadOnlyMemory<byte> FilterChunk(PluginContext context, ReadOnlyMemory<byte> data, bool isLast)
    {
        var state = AiRequestState.For(context, services.Time);
        if (state.ResponseBodySent)
        {
            return data;
        }

        if (state.ResponseEnded)
        {
            return ReadOnlyMemory<byte>.Empty;
        }

        if (state.StreamMode != true && state.ResponseBody is { } body && state.ResponseBodySource != state.LastSentResponseSource)
        {
            return SendFullBody(Context(context, null), body);
        }

        var chunk = new AiBodyChunk(data, isLast);
        var filterContext = Context(context, chunk);
        RunStage(filterContext, AiStage.Streaming, exitOnFailure: false);
        state.ResponseEnded = chunk.EndsResponse;
        if (isLast || chunk.EndsResponse)
        {
            RunStage(filterContext, AiStage.ResponsePreProcessing, exitOnFailure: false);
        }

        return chunk.Data;
    }

    public void Log(PluginContext context) => RunStage(Context(context, null), AiStage.ResponsePostProcessing, exitOnFailure: false);

    private ReadOnlyMemory<byte> SendFullBody(AiFilterContext context, byte[] body)
    {
        var state = context.State;
        RunStage(context, AiStage.ResponsePreProcessing, exitOnFailure: false);
        state.LastSentResponseSource = state.ResponseBodySource;
        state.ResponseEnded = true;
        return state.AcceptGzip == true ? LlmGzip.Deflate(body) : body;
    }

    private AiFilterContext Context(PluginContext context, AiBodyChunk? chunk) =>
        new(context, config, AiRequestState.For(context, services.Time), services) { Identity = identity, Chunk = chunk };

    private async ValueTask RunRequestStageAsync(AiFilterContext context, AiStage stage)
    {
        foreach (var filter in Pipeline.StageFilters(stage))
        {
            if (!context.State.ExecutedFilters.Add(filter.Name))
            {
                continue;
            }

            var result = await ((IAiRequestFilter)filter).RunAsync(context);
            if (!result.IsSuccess)
            {
                Fail(context, filter.Name, result.Error!, exit: true);
                return;
            }
        }
    }

    private void RunStage(AiFilterContext context, AiStage stage, bool exitOnFailure)
    {
        foreach (var filter in Pipeline.StageFilters(stage))
        {
            if (!context.State.ExecutedFilters.Add(filter.Name) && stage != AiStage.Streaming)
            {
                continue;
            }

            var result = ((IAiResponseFilter)filter).Run(context);
            if (!result.IsSuccess)
            {
                Fail(context, filter.Name, result.Error!, exitOnFailure);
                return;
            }
        }
    }

    private void Fail(AiFilterContext context, string name, string error, bool exit)
    {
        AiLog.FilterFailed(services.Logger, name, error);
        if (exit)
        {
            context.Plugin.Response.Exit(InternalError);
        }
    }
}
