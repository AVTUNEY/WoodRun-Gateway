using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace WoodRun.Clustering.Tests;

public sealed class ClusterTlsTests
{
    private static readonly DateTimeOffset _notBefore = DateTimeOffset.UtcNow.AddDays(-1);
    private static readonly DateTimeOffset _notAfter = DateTimeOffset.UtcNow.AddDays(30);

    [Fact]
    public void AcceptsDataPlane_SharedModeWithTheSameCertificate_Accepts()
    {
        using var certificate = SelfSigned("cluster");
        var tls = new ClusterTls(ClusterTls.SharedMode, certificate, null, null);

        Assert.True(tls.AcceptsDataPlane(certificate));
    }

    [Fact]
    public void AcceptsDataPlane_SharedModeWithAnotherCertificate_Rejects()
    {
        using var certificate = SelfSigned("cluster");
        using var other = SelfSigned("cluster");
        var tls = new ClusterTls(ClusterTls.SharedMode, certificate, null, null);

        Assert.False(tls.AcceptsDataPlane(other));
        Assert.False(tls.AcceptsDataPlane(null));
    }

    [Fact]
    public void AcceptsControlPlane_PkiModeWithChainAndName_Accepts()
    {
        using var authority = Authority();
        using var controlPlane = IssuedBy(authority, "cp.example.test");
        var tls = new ClusterTls(ClusterTls.PkiMode, controlPlane, [authority], "cp.example.test");

        Assert.True(tls.AcceptsControlPlane(controlPlane, "10.0.0.1"));
    }

    [Fact]
    public void AcceptsControlPlane_PkiModeWithWrongName_Rejects()
    {
        using var authority = Authority();
        using var controlPlane = IssuedBy(authority, "cp.example.test");
        var tls = new ClusterTls(ClusterTls.PkiMode, controlPlane, [authority], null);

        Assert.False(tls.AcceptsControlPlane(controlPlane, "other.example.test"));
    }

    [Fact]
    public void AcceptsDataPlane_PkiModeWithUnknownAuthority_Rejects()
    {
        using var authority = Authority();
        using var stranger = Authority();
        using var dataPlane = IssuedBy(stranger, "dp.example.test");
        using var controlPlane = IssuedBy(authority, "cp.example.test");
        var tls = new ClusterTls(ClusterTls.PkiMode, controlPlane, [authority], null);

        Assert.False(tls.AcceptsDataPlane(dataPlane));
    }

    private static X509Certificate2 SelfSigned(string name)
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        return Request(name, key).CreateSelfSigned(_notBefore, _notAfter);
    }

    private static X509Certificate2 Authority()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = Request("cluster authority", key);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign, true));
        return request.CreateSelfSigned(_notBefore, _notAfter);
    }

    private static X509Certificate2 IssuedBy(X509Certificate2 authority, string name)
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = Request(name, key);
        var names = new SubjectAlternativeNameBuilder();
        names.AddDnsName(name);
        request.CertificateExtensions.Add(names.Build());
        using var issued = request.Create(authority, _notBefore, _notAfter, RandomNumberGenerator.GetBytes(8));
        return issued.CopyWithPrivateKey(key);
    }

    private static CertificateRequest Request(string name, ECDsa key) =>
        new($"CN={name}", key, HashAlgorithmName.SHA256);
}
