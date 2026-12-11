using System.Buffers;
using Microsoft.Extensions.Logging;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Proxy.Plugins;

internal sealed class StreamingBodyFilters(PluginContext context, PluginStep<IBodyFilterPhase>[] steps, ILogger logger, Timing.RequestTiming? timing = null)
{
    private const string Phase = "body_filter";

    private readonly ArrayBufferWriter<byte>?[] _held = new ArrayBufferWriter<byte>?[steps.Length];

    public ReadOnlyMemory<byte> Filter(ReadOnlyMemory<byte> chunk, bool isLast)
    {
        using var phase = timing?.Measure(Phase);
        using var group = timing?.PluginGroup(steps.Length);
        context.Phase = PluginPhase.BodyFilter;
        for (var index = 0; index < steps.Length; index++)
        {
            using var measurement = timing?.Plugin(steps[index].Name, steps[index].Id);
            chunk = steps[index].Handler is IStreamingBodyFilterPhase streaming
                ? FilterStreaming(steps[index].Name, streaming, chunk, isLast)
                : FilterHeld(index, chunk, isLast);
        }

        return chunk;
    }

    private ReadOnlyMemory<byte> FilterStreaming(string name, IStreamingBodyFilterPhase handler, ReadOnlyMemory<byte> chunk, bool isLast)
    {
        try
        {
            return handler.FilterChunk(context, chunk, isLast);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            PluginLog.PhaseFailed(logger, name, Phase, exception);
            return chunk;
        }
    }

    private ReadOnlyMemory<byte> FilterHeld(int index, ReadOnlyMemory<byte> chunk, bool isLast)
    {
        var held = _held[index] ??= new ArrayBufferWriter<byte>();
        held.Write(chunk.Span);
        if (!isLast)
        {
            return ReadOnlyMemory<byte>.Empty;
        }

        try
        {
            return steps[index].Handler.FilterBody(context, held.WrittenMemory);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            PluginLog.PhaseFailed(logger, steps[index].Name, Phase, exception);
            return held.WrittenMemory;
        }
    }
}
