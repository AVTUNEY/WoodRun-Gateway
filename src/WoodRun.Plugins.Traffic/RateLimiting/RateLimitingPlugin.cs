using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Plugins.Traffic.RateLimiting;

internal sealed class RateLimitingPlugin(RateLimitingConfig config, RateLimitingPolicy policy, RateLimitingScope scope, TimeProvider time) : IPluginHandler, IAccessPhase
{
    private readonly IReadOnlyList<(string Period, double Limit)> _limits = config.Limits();

    public async ValueTask AccessAsync(PluginContext context)
    {
        var now = time.GetUtcNow().ToUnixTimeSeconds() * 1000;
        var identifier = RateLimitingIdentifier.For(context, config);
        IReadOnlyList<RateLimitUsage>? usage;
        try
        {
            usage = await UsageAsync(identifier, now, context.Http.RequestAborted);
        }
        catch (Exception exception) when (config.FaultTolerant && exception is IOException or System.Net.Sockets.SocketException or TimeoutException or OperationCanceledException or System.Data.Common.DbException)
        {
            usage = null;
        }

        if (usage is not null && RateLimitHeaders.Apply(context, config, usage, now) is not null)
        {
            context.Response.Error((int)config.ErrorCode, config.ErrorMessage);
            return;
        }

        policy.Increment(config, scope, identifier, _limits, now);
    }

    private async Task<IReadOnlyList<RateLimitUsage>> UsageAsync(string identifier, long now, CancellationToken cancellationToken)
    {
        var usage = new List<RateLimitUsage>(_limits.Count);
        foreach (var (period, limit) in _limits)
        {
            var current = await policy.UsageAsync(config, scope, identifier, period, now, cancellationToken);
            usage.Add(new RateLimitUsage(period, limit, limit - current));
        }

        return usage;
    }
}
