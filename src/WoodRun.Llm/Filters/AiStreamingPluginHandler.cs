using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Llm.Filters;

public sealed class AiStreamingPluginHandler(AiPhaseRunner runner) : IPluginHandler, IAccessPhase, IHeaderFilterPhase, IStreamingBodyFilterPhase, ILogPhase
{
    public ValueTask AccessAsync(PluginContext context) => runner.AccessAsync(context);

    public void HeaderFilter(PluginContext context) => runner.HeaderFilter(context);

    public ReadOnlyMemory<byte> FilterChunk(PluginContext context, ReadOnlyMemory<byte> chunk, bool isLast) =>
        runner.FilterChunk(context, chunk, isLast);

    public ReadOnlyMemory<byte> FilterBody(PluginContext context, ReadOnlyMemory<byte> body)
    {
        var first = runner.FilterChunk(context, body, isLast: false);
        var last = runner.FilterChunk(context, ReadOnlyMemory<byte>.Empty, isLast: true);
        if (last.IsEmpty)
        {
            return first;
        }

        var combined = new byte[first.Length + last.Length];
        first.CopyTo(combined);
        last.CopyTo(combined.AsMemory(first.Length));
        return combined;
    }

    public void Log(PluginContext context) => runner.Log(context);
}
