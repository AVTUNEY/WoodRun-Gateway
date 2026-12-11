using System.Security.Cryptography.X509Certificates;
using WoodRun.Proxy.Snapshots;

namespace WoodRun.Proxy;

public static class ProxyTls
{
    public static Func<string?, X509Certificate2> Selector(ProxySnapshotProvider snapshots, X509Certificate2 defaultCertificate)
    {
        ArgumentNullException.ThrowIfNull(snapshots);
        return serverName => snapshots.Current.Certificates.Find(serverName) ?? defaultCertificate;
    }

    public static Func<string?, X509Certificate2> HttpSelector(ProxySnapshotProvider snapshots, Func<string?, X509Certificate2> fallback)
    {
        ArgumentNullException.ThrowIfNull(snapshots);
        ArgumentNullException.ThrowIfNull(fallback);
        return serverName => FromPlugins(snapshots.Current, serverName) ?? fallback(serverName);
    }

    private static X509Certificate2? FromPlugins(ProxySnapshot snapshot, string? serverName)
    {
        if (string.IsNullOrEmpty(serverName) || snapshot.Plugins.Certificates.Length == 0 || snapshot.Certificates.Find(serverName) is not null)
        {
            return null;
        }

        foreach (var phase in snapshot.Plugins.Certificates)
        {
            if (phase.SelectCertificate(serverName) is { } selected)
            {
                return selected;
            }
        }

        return null;
    }
}
