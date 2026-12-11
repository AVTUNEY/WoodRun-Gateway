using WoodRun.Pdk.Context;

namespace WoodRun.Pdk.Plugins;

public interface IRewritePhase
{
    ValueTask RewriteAsync(PluginContext context);
}
