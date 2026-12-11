using WoodRun.Pdk.Context;

namespace WoodRun.Plugins.Traffic.RateLimiting;

internal static class RateLimitingIdentifier
{
    public static string For(PluginContext context, RateLimitingConfig config)
    {
        var identifier = config.LimitBy switch
        {
            "service" => context.Service?.Id,
            "consumer" => context.Client.Consumer?.Id ?? context.Client.Credential?.Id,
            "credential" => context.Client.Credential?.Id,
            "header" => config.HeaderName is { } header ? context.Request.GetHeader(header) : null,
            "path" => context.Request.Path == config.Path ? config.Path : null,
            _ => null,
        };
        return identifier ?? context.Client.ForwardedIp?.ToString() ?? "";
    }
}
