using WoodRun.Core.Tools;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;
using WoodRun.Pdk.Streams;

namespace WoodRun.Plugins.Traffic.IpRestriction;

internal sealed class IpRestrictionPlugin(IpRestrictionConfig config) : IPluginHandler, IAccessPhase, IPrereadPhase
{
    private const int DefaultStatus = 403;

    private readonly IpRange[] _deny = Ranges(config.Deny);
    private readonly IpRange[] _allow = Ranges(config.Allow);

    public ValueTask AccessAsync(PluginContext context)
    {
        var address = context.Client.ForwardedIp;
        if (address is null)
        {
            context.Response.Error(DefaultStatus, "Cannot identify the client IP address, unix domain sockets are not supported.");
            return ValueTask.CompletedTask;
        }

        if ((_deny.Length > 0 && Matches(_deny, address)) || (_allow.Length > 0 && !Matches(_allow, address)))
        {
            context.Response.Error(config.Status is { } status ? (int)status : DefaultStatus, config.Message ?? $"IP address not allowed: {address}");
        }

        return ValueTask.CompletedTask;
    }

    public ValueTask PrereadAsync(StreamContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var address = context.ClientIp;
        if (address is null || (_deny.Length > 0 && Matches(_deny, address)) || (_allow.Length > 0 && !Matches(_allow, address)))
        {
            context.Exit(config.Status is { } status ? (int)status : DefaultStatus);
        }

        return ValueTask.CompletedTask;
    }

    private static bool Matches(IpRange[] ranges, System.Net.IPAddress address)
    {
        foreach (var range in ranges)
        {
            if (range.Contains(address))
            {
                return true;
            }
        }

        return false;
    }

    private static IpRange[] Ranges(IReadOnlyList<string>? entries) =>
        [.. (entries ?? []).Select(static entry => IpRange.TryParse(entry, out var range) ? range : (IpRange?)null).OfType<IpRange>()];
}
