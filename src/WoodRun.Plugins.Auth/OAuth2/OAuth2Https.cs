using System.Net;
using WoodRun.Pdk.Context;

namespace WoodRun.Plugins.Auth.OAuth2;

internal sealed class OAuth2Https(IReadOnlyList<IPNetwork> trustedIps, bool acceptTerminated)
{
    private const string Https = "https";
    private const string ForwardedProto = "X-Forwarded-Proto";
    private const string MultipleProtocols = "Only one X-Forwarded-Proto header allowed";

    public (bool IsHttps, string? Error) Check(PluginContext context)
    {
        if (string.Equals(context.Request.Scheme, Https, StringComparison.OrdinalIgnoreCase))
        {
            return (true, null);
        }

        if (!acceptTerminated || !IsTrusted(context.Client.Ip))
        {
            return (false, null);
        }

        var values = context.Request.GetHeaderValues(ForwardedProto);
        if (values.Count == 0)
        {
            return (false, null);
        }

        var scheme = string.Join(',', values.ToArray());
        if (scheme.Contains(',', StringComparison.Ordinal))
        {
            return (false, MultipleProtocols);
        }

        return (string.Equals(scheme, Https, StringComparison.OrdinalIgnoreCase), null);
    }

    private bool IsTrusted(IPAddress? address)
    {
        if (address is null)
        {
            return false;
        }

        foreach (var network in trustedIps)
        {
            if (network.Contains(address))
            {
                return true;
            }
        }

        return false;
    }
}
