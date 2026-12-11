using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Globalization;
using System.Security.Cryptography.X509Certificates;
using WoodRun.Core.Entities;
using WoodRun.Core.Snapshots;

namespace WoodRun.Proxy.Tls;

public sealed class UpstreamTlsMaterial
{
    private readonly FrozenDictionary<string, X509Certificate2> _clientCertificates;
    private readonly FrozenDictionary<string, X509Certificate2> _authorities;
    private readonly ConcurrentDictionary<string, ServiceTlsProfile> _profiles = new(StringComparer.Ordinal);

    private UpstreamTlsMaterial(FrozenDictionary<string, X509Certificate2> clientCertificates, FrozenDictionary<string, X509Certificate2> authorities)
    {
        _clientCertificates = clientCertificates;
        _authorities = authorities;
    }

    public static UpstreamTlsMaterial Build(ConfigSnapshot config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return new UpstreamTlsMaterial(
            config.Certificates.Items.ToFrozenDictionary(static certificate => certificate.Id, static certificate => SniCertificates.Load(certificate.Cert, certificate.Key), StringComparer.Ordinal),
            config.CaCertificates.Items.ToFrozenDictionary(static authority => authority.Id, static authority => X509Certificate2.CreateFromPem(authority.Cert), StringComparer.Ordinal));
    }

    public ServiceTlsProfile For(Service service)
    {
        ArgumentNullException.ThrowIfNull(service);
        if (service.ClientCertificate is null && service.CaCertificates is not { Count: > 0 } && service.TlsVerifyDepth is null)
        {
            return ServiceTlsProfile.None;
        }

        return _profiles.GetOrAdd(service.Id, _ => new ServiceTlsProfile(
            ClientCertificate(service.ClientCertificate?.Id),
            Authorities(service.CaCertificates),
            service.TlsVerifyDepth,
            string.Create(CultureInfo.InvariantCulture, $"{service.ClientCertificate?.Id}|{string.Join(',', service.CaCertificates ?? [])}|{service.TlsVerifyDepth}")));
    }

    public X509Certificate2? ClientCertificate(string? id) => id is not null && _clientCertificates.TryGetValue(id, out var certificate) ? certificate : null;

    public X509Certificate2Collection? Authorities(IReadOnlyList<string>? ids)
    {
        if (ids is not { Count: > 0 })
        {
            return null;
        }

        var collection = new X509Certificate2Collection();
        foreach (var id in ids)
        {
            if (_authorities.TryGetValue(id, out var authority))
            {
                collection.Add(authority);
            }
        }

        return collection;
    }
}
