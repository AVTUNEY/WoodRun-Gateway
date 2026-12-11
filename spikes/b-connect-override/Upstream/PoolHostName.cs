using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace WoodRun.Spikes.ConnectOverride.Upstream;

internal static class PoolHostName
{
    private const string Suffix = ".pool.invalid";
    private const int HashBytes = 16;
    private const string NoTls = "plain";

    public static string For(UpstreamPlan plan)
    {
        var tls = plan.Tls is null
            ? NoTls
            : string.Create(CultureInfo.InvariantCulture, $"{plan.Tls.ServerName}|{plan.Tls.Verify}|{plan.Tls.Http2}");
        var key = string.Create(CultureInfo.InvariantCulture, $"{plan.Endpoint}|{tls}|{plan.WriteTimeout.Ticks}");
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(key));
        return Convert.ToHexStringLower(hash.AsSpan(0, HashBytes)) + Suffix;
    }
}
