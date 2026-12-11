using WoodRun.Pdk.Context;

namespace WoodRun.Plugins.Auth.OAuth2;

internal static class OAuth2Services
{
    public static string? CurrentServiceId(PluginContext context, OAuth2Config config) =>
        config.GlobalCredentials ? null : context.Service?.Id;

    public static string? TokenServiceId(PluginContext context, OAuth2Config config)
    {
        if (config.GlobalCredentials)
        {
            return null;
        }

        return context.Service?.Id ?? throw new InvalidOperationException("attempt to index local 'service' (a nil value)");
    }
}
