using System.Text.Json.Nodes;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Host.Tests.Plugins;

internal sealed class ExitPlugin(string mode) : IPluginHandler, IAccessPhase, IRewritePhase
{
    public ValueTask RewriteAsync(PluginContext context)
    {
        if (context.Request.GetHeader("X-Rewrite-Exit") is not null)
        {
            context.Response.Exit(418, "short and stout", [new("Content-Type", "text/plain")]);
        }

        return ValueTask.CompletedTask;
    }

    public ValueTask AccessAsync(PluginContext context)
    {
        if (context.Request.GetHeader("X-Exit") is null)
        {
            return ValueTask.CompletedTask;
        }

        switch (mode)
        {
            case "json":
                context.Response.ExitJson(403, new JsonObject { ["message"] = "go/away" }, [new("X-Exit-Reason", "test")]);
                break;
            case "error":
                context.Response.Error(401, "Unauthorized", [new("WWW-Authenticate", "Key")]);
                break;
            case "throw":
                throw new InvalidOperationException("plugin failure");
            default:
                context.Response.Exit(200, "bye");
                break;
        }

        return ValueTask.CompletedTask;
    }
}
