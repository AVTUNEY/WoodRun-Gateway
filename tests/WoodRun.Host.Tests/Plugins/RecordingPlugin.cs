using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Host.Tests.Plugins;

internal sealed class RecordingPlugin(string name, string tag, Journal journal) : IPluginHandler, IAccessPhase, IHeaderFilterPhase, ILogPhase
{
    public ValueTask AccessAsync(PluginContext context)
    {
        journal.Add($"access:{name}:{tag}");
        context.ServiceRequest.SetHeader("X-Seen-" + name, tag);
        return ValueTask.CompletedTask;
    }

    public void HeaderFilter(PluginContext context)
    {
        journal.Add($"header_filter:{name}:{tag}");
        context.Response.SetHeader("X-Filter-" + name, tag);
    }

    public void Log(PluginContext context) => journal.Add($"log:{name}:{context.Response.Source}:{context.Response.Status}");
}
