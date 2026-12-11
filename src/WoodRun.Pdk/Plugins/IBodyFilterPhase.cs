using WoodRun.Pdk.Context;

namespace WoodRun.Pdk.Plugins;

public interface IBodyFilterPhase
{
    ReadOnlyMemory<byte> FilterBody(PluginContext context, ReadOnlyMemory<byte> body);
}
