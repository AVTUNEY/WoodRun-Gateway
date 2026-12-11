using WoodRun.Pdk.Consumers;
using WoodRun.Pdk.Context;

namespace WoodRun.Plugins.Auth.KeyAuth;

internal static class AnonymousConsumer
{
    public static void Apply(PluginContext context, string anonymous)
    {
        if (context.Client.LoadConsumer(anonymous, searchByUsername: true) is not { } consumer)
        {
            context.Response.Error(500, $"anonymous consumer {anonymous} is configured but doesn't exist");
            return;
        }

        ConsumerHeaders.Authenticate(context, consumer, null, null);
    }
}
