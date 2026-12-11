using System.Security.Cryptography.X509Certificates;
using WoodRun.Clustering;
using WoodRun.Configuration;
using WoodRun.Proxy.Tls;

namespace WoodRun.Host.Hosting;

internal static class ClusterTlsFactory
{
    public static ClusterTls Create(WoodRunConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var cluster = configuration.Cluster;
        var certificate = SniCertificates.Load(Pem(cluster.Certificate), Pem(cluster.CertificateKey));
        X509Certificate2Collection? authorities = null;
        if (cluster.CaCertificate is { Length: > 0 } authority)
        {
            authorities = [];
            authorities.ImportFromPem(Pem(authority));
        }

        return new ClusterTls(cluster.Mtls ?? ClusterTls.SharedMode, certificate, authorities, cluster.ServerName);
    }

    private static string Pem(string? value) => value is null ? "" : File.Exists(value) ? File.ReadAllText(value) : value;
}
