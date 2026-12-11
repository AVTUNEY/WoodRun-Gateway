using WoodRun.Pdk.Context;

namespace WoodRun.Pdk.Plugins;

public interface IAccessPhase
{
    ValueTask AccessAsync(PluginContext context);
}
