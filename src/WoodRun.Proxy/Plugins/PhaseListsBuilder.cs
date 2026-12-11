using WoodRun.Pdk.Plugins;

namespace WoodRun.Proxy.Plugins;

internal sealed class PhaseListsBuilder
{
    private readonly List<PluginStep<IRewritePhase>> _rewrite = [];
    private readonly List<PluginStep<IHeaderFilterPhase>> _headerFilter = [];
    private readonly List<PluginStep<IBodyFilterPhase>> _bodyFilter = [];
    private readonly List<PluginStep<ILogPhase>> _log = [];

    public void Add(string name, IPluginHandler handler, string id, bool includeRewrite)
    {
        if (includeRewrite && handler is IRewritePhase rewrite)
        {
            _rewrite.Add(new(name, rewrite, id));
        }

        if (handler is IHeaderFilterPhase headerFilter)
        {
            _headerFilter.Add(new(name, headerFilter, id));
        }

        if (handler is IBodyFilterPhase bodyFilter)
        {
            _bodyFilter.Add(new(name, bodyFilter, id));
        }

        if (handler is ILogPhase log)
        {
            _log.Add(new(name, log, id));
        }
    }

    public PhaseLists Build() => new([.. _rewrite], [.. _headerFilter], [.. _bodyFilter], [.. _log]);
}
