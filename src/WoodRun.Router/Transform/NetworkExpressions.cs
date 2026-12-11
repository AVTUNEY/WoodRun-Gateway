using System.Globalization;
using System.Text;
using WoodRun.Core.Entities;

namespace WoodRun.Router.Transform;

internal static class NetworkExpressions
{
    public static string? For(string ipField, string portField, IReadOnlyList<RouteEndpoint>? endpoints)
    {
        if (endpoints is null || endpoints.Count == 0)
        {
            return null;
        }

        var buffer = new StringBuilder("(");
        for (var index = 0; index < endpoints.Count; index++)
        {
            var endpoint = endpoints[index];
            if (endpoint.Ip is null && endpoint.Port is null)
            {
                return null;
            }

            var ip = endpoint.Ip is null ? null : IpExpression(ipField, endpoint.Ip);
            var port = endpoint.Port is null ? null : $"{portField} {ExpressionText.OpEqual} {endpoint.Port.Value.ToString(CultureInfo.InvariantCulture)}";
            var text = (ip, port) switch
            {
                (null, _) => port!,
                (_, null) => ip,
                _ => "(" + ip + ExpressionText.And + port + ")",
            };
            ExpressionText.Append(buffer, ExpressionText.Or, text, index == 0);
        }

        return buffer.Append(')').ToString();
    }

    private static string IpExpression(string field, string ip)
    {
        var (address, mask) = Normalize(ip);
        return mask is null
            ? $"{field} {ExpressionText.OpEqual} {address}"
            : $"{field} {ExpressionText.OpIn} {address}/{mask}";
    }

    private static (string Address, string? Mask) Normalize(string ip)
    {
        var slash = ip.IndexOf('/', StringComparison.Ordinal);
        if (slash < 0)
        {
            return (ip, null);
        }

        var address = ip[..slash];
        var maskText = ip[(slash + 1)..];
        if (!int.TryParse(maskText, NumberStyles.None, CultureInfo.InvariantCulture, out var bits))
        {
            return (address, maskText);
        }

        var mask = bits.ToString(CultureInfo.InvariantCulture);
        if (!TryParseIpv4(address, out var value))
        {
            return (address, mask);
        }

        var shift = (32 - bits) & 31;
        var network = (value >> shift) << shift;
        return ($"{network >> 24}.{(network >> 16) & 0xFF}.{(network >> 8) & 0xFF}.{network & 0xFF}", mask);
    }

    private static bool TryParseIpv4(string text, out uint value)
    {
        value = 0;
        var parts = text.Split('.');
        if (parts.Length != 4)
        {
            return false;
        }

        foreach (var part in parts)
        {
            if (!byte.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out var octet))
            {
                return false;
            }

            value = (value << 8) | octet;
        }

        return true;
    }
}
