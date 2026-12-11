using Microsoft.Extensions.Logging;
using WoodRun.Core.Lua;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;
using WoodRun.Plugins.Traffic.RateLimiting;

namespace WoodRun.Plugins.Traffic.ResponseRatelimiting;

internal sealed class ResponseRatelimitingPlugin(ResponseRatelimitingConfig config, ResponseRatelimitingName[] names, ResponseRatelimitingPolicy policy, RateLimitingScope scope, TimeProvider time, ILogger logger)
    : IPluginHandler, IAccessPhase, IHeaderFilterPhase, ILogPhase
{
    private const int TooManyRequests = 429;

    public async ValueTask AccessAsync(PluginContext context)
    {
        if (names.Length == 0)
        {
            return;
        }

        var now = time.GetUtcNow().ToUnixTimeSeconds() * 1000;
        var identifier = Identifier(context);
        double[][] remaining;
        try
        {
            remaining = await RemainingAsync(identifier, now, context.Http.RequestAborted);
        }
        catch (Exception exception) when (config.FaultTolerant && ResponseRatelimitingFaults.IsStorageFault(exception))
        {
            ResponseRatelimitingLog.UsageFailed(logger, exception.Message);
            return;
        }

        if (Blocks(context, remaining))
        {
            return;
        }

        context.SetPluginState(this, new ResponseRatelimitingRequest(identifier, now, remaining));
    }

    public void HeaderFilter(PluginContext context)
    {
        if (context.GetPluginState<ResponseRatelimitingRequest>(this) is not { } request)
        {
            return;
        }

        var increments = ResponseRatelimitingIncrements.Parse(context.Response.GetHeader(config.HeaderName), names);
        request.Increments = increments;
        var stop = false;
        for (var nameIndex = 0; nameIndex < names.Length; nameIndex++)
        {
            var increment = increments?[nameIndex];
            var limits = names[nameIndex].Limits;
            for (var limitIndex = 0; limitIndex < limits.Length; limitIndex++)
            {
                var remaining = request.Remaining[nameIndex][limitIndex];
                if (!config.HideClientHeaders)
                {
                    context.Response.SetHeader(limits[limitIndex].LimitHeader, LuaNumberText.Format(limits[limitIndex].Limit));
                    context.Response.SetHeader(limits[limitIndex].RemainingHeader, LuaNumberText.Format(Math.Max(0, remaining - (increment ?? 0))));
                }

                stop |= increment > 0 && remaining <= 0;
            }
        }

        context.Response.ClearHeader(config.HeaderName);
        if (stop)
        {
            request.StopLog = true;
            context.Response.Exit(TooManyRequests);
        }
    }

    public void Log(PluginContext context)
    {
        if (context.GetPluginState<ResponseRatelimitingRequest>(this) is not { StopLog: false, Increments: { } increments } request)
        {
            return;
        }

        for (var nameIndex = 0; nameIndex < names.Length; nameIndex++)
        {
            if (increments[nameIndex] is { } increment && increment != 0)
            {
                policy.Increment(config, scope, request.Identifier, names[nameIndex].Name, request.NowMilliseconds, increment);
            }
        }
    }

    private async ValueTask<double[][]> RemainingAsync(string identifier, long now, CancellationToken cancellationToken)
    {
        var remaining = new double[names.Length][];
        for (var nameIndex = 0; nameIndex < names.Length; nameIndex++)
        {
            var limits = names[nameIndex].Limits;
            remaining[nameIndex] = new double[limits.Length];
            for (var limitIndex = 0; limitIndex < limits.Length; limitIndex++)
            {
                var usage = await policy.UsageAsync(config, scope, identifier, names[nameIndex].Name, limits[limitIndex].Period, now, cancellationToken);
                remaining[nameIndex][limitIndex] = limits[limitIndex].Limit - usage;
            }
        }

        return remaining;
    }

    private bool Blocks(PluginContext context, double[][] remaining)
    {
        for (var nameIndex = 0; nameIndex < names.Length; nameIndex++)
        {
            var lowest = double.NaN;
            foreach (var value in remaining[nameIndex])
            {
                if (config.BlockOnFirstViolation && value == 0)
                {
                    context.Response.Error(TooManyRequests, names[nameIndex].ViolationMessage);
                    return true;
                }

                lowest = double.IsNaN(lowest) || value < lowest ? value : lowest;
            }

            context.ServiceRequest.SetHeader(names[nameIndex].UpstreamHeader, LuaNumberText.Format(lowest));
        }

        return false;
    }

    private string Identifier(PluginContext context)
    {
        var client = context.Client;
        var identifier = config.LimitBy switch
        {
            "consumer" => client.Consumer?.Id ?? client.Credential?.Id,
            "credential" => client.Credential?.Id,
            _ => null,
        };
        return identifier ?? client.ForwardedIp?.ToString() ?? "";
    }
}
