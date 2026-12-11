using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Plugins.Traffic.BotDetection;

internal sealed class BotDetectionPlugin(BotDetectionCache cache) : IPluginHandler, IAccessPhase
{
    private const string UserAgent = "User-Agent";
    private const string OnlyOneUserAgent = "Only one User-Agent header allowed";

    public ValueTask AccessAsync(PluginContext context)
    {
        var userAgents = context.Request.GetHeaderValues(UserAgent);
        if (userAgents.Count > 1)
        {
            context.Response.Error(StatusCodes.BadRequest, OnlyOneUserAgent);
            return ValueTask.CompletedTask;
        }

        if (userAgents.Count == 1 && userAgents[0] is { } userAgent && cache.Examine(userAgent) > BotDetectionMatch.Allow)
        {
            context.Response.Error(StatusCodes.Forbidden);
        }

        return ValueTask.CompletedTask;
    }

    private static class StatusCodes
    {
        public const int BadRequest = 400;
        public const int Forbidden = 403;
    }
}
