using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Llm.Filters;

public sealed class AiPluginHandler(AiPhaseRunner runner) : IPluginHandler, IAccessPhase, IHeaderFilterPhase, ILogPhase
{
    public ValueTask AccessAsync(PluginContext context) => runner.AccessAsync(context);

    public void HeaderFilter(PluginContext context) => runner.HeaderFilter(context);

    public void Log(PluginContext context) => runner.Log(context);
}
