using WoodRun.Pdk.Context;

namespace WoodRun.Pdk.Plugins;

public interface IHeaderFilterPhase
{
    void HeaderFilter(PluginContext context);
}
