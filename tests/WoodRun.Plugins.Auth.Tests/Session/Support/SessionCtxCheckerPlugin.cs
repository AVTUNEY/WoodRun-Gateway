using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Plugins.Auth.Tests.Session.Support;

internal sealed class SessionCtxCheckerPlugin(string field, IReadOnlyList<string> values) : IPluginHandler, IAccessPhase
{
    public ValueTask AccessAsync(PluginContext context)
    {
        context.Shared[field] = values;
        return ValueTask.CompletedTask;
    }
}
