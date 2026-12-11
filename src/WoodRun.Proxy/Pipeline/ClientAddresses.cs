using System.Net;
using Microsoft.AspNetCore.Http;

namespace WoodRun.Proxy.Pipeline;

internal static class ClientAddresses
{
    private const string ForwardedFor = "X-Forwarded-For";

    public static IPAddress? Connection(HttpContext context) => Normalize(context.Connection.RemoteIpAddress);

    public static IPAddress? Client(HttpContext context, ProxyOptions options)
    {
        var connection = Connection(context);
        if (connection is null || options.RealIpHeader is not { Length: > 0 } header || !options.IsTrusted(connection))
        {
            return connection;
        }

        if (!context.Request.Headers.TryGetValue(header, out var values) || values.Count == 0)
        {
            return connection;
        }

        var value = string.Join(", ", values.OfType<string>());
        if (!string.Equals(header, ForwardedFor, StringComparison.OrdinalIgnoreCase))
        {
            return Parse(value.Trim()) ?? connection;
        }

        return FromForwardedFor(value, options) ?? connection;
    }

    private static IPAddress? FromForwardedFor(string value, ProxyOptions options)
    {
        var entries = value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (entries.Length == 0)
        {
            return null;
        }

        if (!options.RealIpRecursive)
        {
            return Parse(entries[^1]);
        }

        for (var index = entries.Length - 1; index >= 0; index--)
        {
            if (Parse(entries[index]) is not { } address)
            {
                return null;
            }

            if (!options.IsTrusted(address) || index == 0)
            {
                return address;
            }
        }

        return null;
    }

    private static IPAddress? Parse(string text) => IPAddress.TryParse(text, out var address) ? Normalize(address) : null;

    private static IPAddress? Normalize(IPAddress? address) => address is { IsIPv4MappedToIPv6: true } ? address.MapToIPv4() : address;
}
