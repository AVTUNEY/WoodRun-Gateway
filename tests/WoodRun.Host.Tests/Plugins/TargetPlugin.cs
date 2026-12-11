using System.Globalization;
using System.Text.Json.Nodes;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Host.Tests.Plugins;

internal sealed class TargetPlugin(JsonObject config) : IPluginHandler, IAccessPhase, IHeaderFilterPhase
{
    public ValueTask AccessAsync(PluginContext context)
    {
        var service = context.ServiceRequest;
        service.SetScheme(config["scheme"]!.GetValue<string>());
        service.SetTarget(config["host"]!.GetValue<string>(), int.Parse(config["port"]!.GetValue<string>(), CultureInfo.InvariantCulture));
        service.SetPath("/targeted");
        if (config["buffer"]!.GetValue<string>() == "yes")
        {
            service.EnableBuffering();
        }

        return ValueTask.CompletedTask;
    }

    public void HeaderFilter(PluginContext context)
    {
        var upstream = context.ServiceResponse;
        context.Response.SetHeader("X-Upstream-Status", upstream.Status?.ToString(CultureInfo.InvariantCulture) ?? "none");
        context.Response.SetHeader("X-Upstream-Type", upstream.GetHeader("Content-Type") ?? "none");
        context.Response.SetHeader("X-Buffered-Length", upstream.GetRawBody()?.Length.ToString(CultureInfo.InvariantCulture) ?? "none");
    }
}
