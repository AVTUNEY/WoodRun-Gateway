using System.Globalization;
using System.Net;

namespace WoodRun.Spikes.ConnectOverride.Upstream;

internal static class UpstreamHostHeader
{
    public static string For(ServiceDefinition service) =>
        service.Port == ServiceProtocols.DefaultPort(service.Protocol)
            ? service.Host
            : string.Create(CultureInfo.InvariantCulture, $"{service.Host}:{service.Port}");

    public static string WithoutPort(string hostHeader)
    {
        if (hostHeader.StartsWith('['))
        {
            var closing = hostHeader.IndexOf(']', StringComparison.Ordinal);
            return closing < 0 ? hostHeader : hostHeader[1..closing];
        }

        var colon = hostHeader.IndexOf(':', StringComparison.Ordinal);
        var isHostWithPort = colon >= 0 && colon == hostHeader.LastIndexOf(':');
        return isHostWithPort ? hostHeader[..colon] : hostHeader;
    }

    public static string? ServerNameFor(string hostHeader)
    {
        var name = WithoutPort(hostHeader);
        return IPAddress.TryParse(name, out _) ? null : name;
    }
}
