using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace WoodRun.Proxy.Connections;

internal sealed class PoolHostNames
{
    private const string Suffix = ".pool.invalid";
    private const int HashBytes = 16;
    private const string NoTls = "plain";
    private const int Capacity = 100_000;

    private readonly ConcurrentDictionary<PoolKey, string> _names = new();

    public string For(UpstreamPlan plan)
    {
        var tls = plan.Tls;
        var key = new PoolKey(plan.Endpoint, tls is not null, tls?.ServerName, tls?.Verify ?? false, tls?.Http2 ?? false, tls?.Identity, plan.Http2, plan.WriteTimeout.Ticks);
        if (_names.TryGetValue(key, out var name))
        {
            return name;
        }

        if (_names.Count >= Capacity)
        {
            _names.Clear();
        }

        return _names.GetOrAdd(key, static key => Compute(key));
    }

    private static string Compute(PoolKey key)
    {
        var tls = !key.HasTls
            ? NoTls
            : string.Create(CultureInfo.InvariantCulture, $"{key.ServerName}|{key.Verify}|{key.TlsHttp2}|{key.Identity}");
        var text = string.Create(CultureInfo.InvariantCulture, $"{key.Endpoint}|{tls}|{key.Http2}|{key.WriteTimeoutTicks}");
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(text));
        return Convert.ToHexStringLower(hash.AsSpan(0, HashBytes)) + Suffix;
    }

    private readonly record struct PoolKey(IPEndPoint Endpoint, bool HasTls, string? ServerName, bool Verify, bool TlsHttp2, string? Identity, bool Http2, long WriteTimeoutTicks);
}
