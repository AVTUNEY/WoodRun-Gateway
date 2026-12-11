using WoodRun.Pdk.Context;

namespace WoodRun.Pdk.Plugins;

public interface IStreamingBodyFilterPhase : IBodyFilterPhase
{
    ReadOnlyMemory<byte> FilterChunk(PluginContext context, ReadOnlyMemory<byte> chunk, bool isLast);
}
