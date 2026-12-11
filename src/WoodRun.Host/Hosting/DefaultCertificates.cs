using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using WoodRun.Configuration;
using WoodRun.Proxy.Tls;

namespace WoodRun.Host.Hosting;

internal static class DefaultCertificates
{
    private const string Subject = "C=US, ST=California, L=San Francisco, O=WoodRun, OU=IT Department, CN=localhost";
    private const int ValidityYears = 20;
    private const int RsaKeySize = 2048;

    public static X509Certificate2 Proxy(WoodRunConfiguration configuration) =>
        Load(configuration, configuration.Tls.Proxy, "ssl_cert_default", "ssl_cert_key_default");

    public static X509Certificate2 Admin(WoodRunConfiguration configuration) =>
        Load(configuration, configuration.Tls.Admin, "admin_ssl_cert_default", "admin_ssl_cert_key_default");

    public static X509Certificate2 Status(WoodRunConfiguration configuration) =>
        Load(configuration, configuration.Tls.Status, "status_ssl_cert_default", "status_ssl_cert_key_default");

    private static X509Certificate2 Load(WoodRunConfiguration configuration, CertificatePair configured, string certificateKey, string privateKeyKey)
    {
        if (!configured.Certificates.IsEmpty && !configured.Keys.IsEmpty)
        {
            return SniCertificates.Load(Pem(configured.Certificates[0]), Pem(configured.Keys[0]));
        }

        var certificatePath = Path(configuration, certificateKey);
        var keyPath = Path(configuration, privateKeyKey);
        if (!File.Exists(certificatePath) || !File.Exists(keyPath))
        {
            Generate(certificatePath, keyPath);
        }

        return SniCertificates.Load(File.ReadAllText(certificatePath), File.ReadAllText(keyPath));
    }

    private static string Pem(string value) => File.Exists(value) ? File.ReadAllText(value) : value;

    private static string Path(WoodRunConfiguration configuration, string key) =>
        configuration.Values.TryGetValue(key, out var value) && value is StringValue text
            ? text.Value
            : System.IO.Path.Combine(configuration.Prefix, "ssl", key + ".pem");

    private static void Generate(string certificatePath, string keyPath)
    {
        using var key = RSA.Create(RsaKeySize);
        var request = new CertificateRequest(Subject, key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var now = DateTimeOffset.UtcNow;
        using var certificate = request.CreateSelfSigned(now.AddDays(-1), now.AddYears(ValidityYears));
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(certificatePath)!);
        File.WriteAllText(certificatePath, certificate.ExportCertificatePem());
        File.WriteAllText(keyPath, key.ExportPkcs8PrivateKeyPem());
    }
}
