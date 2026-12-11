using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Host.Tests.Plugins;

internal sealed class AuthPlugin : IPluginHandler, IAccessPhase
{
    public ValueTask AccessAsync(PluginContext context)
    {
        if (context.Request.GetHeader("X-Consumer") is { } username && context.Client.LoadConsumer(username, searchByUsername: true) is { } consumer)
        {
            context.Client.Authenticate(consumer, null);
        }

        return ValueTask.CompletedTask;
    }
}
