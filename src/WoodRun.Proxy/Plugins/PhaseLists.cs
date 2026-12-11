using WoodRun.Pdk.Plugins;

namespace WoodRun.Proxy.Plugins;

internal sealed record PhaseLists(
    PluginStep<IRewritePhase>[] Rewrite,
    PluginStep<IHeaderFilterPhase>[] HeaderFilter,
    PluginStep<IBodyFilterPhase>[] BodyFilter,
    PluginStep<ILogPhase>[] Log)
{
    public static PhaseLists Empty { get; } = new([], [], [], []);

    public bool HasStreamingBodyFilter { get; } = ContainsStreaming(BodyFilter);

    private static bool ContainsStreaming(PluginStep<IBodyFilterPhase>[] steps)
    {
        foreach (var step in steps)
        {
            if (step.Handler is IStreamingBodyFilterPhase)
            {
                return true;
            }
        }

        return false;
    }
}
