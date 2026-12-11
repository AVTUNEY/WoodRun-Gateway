using WoodRun.Configuration.Tests.Support;

namespace WoodRun.Configuration.Tests.Ssl;

internal sealed class ListenerCertificateCases(string listenProperty, string certificatePrefix, Func<WoodRunConfiguration, CertificatePair> select)
{
    private string CertificateProperty => certificatePrefix + "ssl_cert";

    private string KeyProperty => certificatePrefix + "ssl_cert_key";

    public void DoesNotCheckCertificateAndKey_WhenSslIsOff()
    {
        var result = TestConfiguration.Load(overrides: new() { [listenProperty] = "127.0.0.1:123", [CertificateProperty] = "/path/cert.pem" });
        Assert.Null(result.Error);
        Assert.NotNull(result.Configuration);

        result = TestConfiguration.Load(overrides: new() { [listenProperty] = "ssl:23", [CertificateProperty] = "/path/cert.pem" });
        Assert.Null(result.Error);
        Assert.NotNull(result.Configuration);
    }

    public void RequiresBothCertificateAndKey(string? sslListen)
    {
        var result = TestConfiguration.Load(overrides: With(sslListen, new() { [CertificateProperty] = "/path/cert.pem" }));
        Assert.Equal(KeyProperty + " must be specified", result.Error);
        Assert.Null(result.Configuration);

        result = TestConfiguration.Load(overrides: With(sslListen, new() { [KeyProperty] = "/path/key.pem" }));
        Assert.Equal(CertificateProperty + " must be specified", result.Error);
        Assert.Null(result.Configuration);

        result = TestConfiguration.Load(overrides: With(sslListen, new() { [CertificateProperty] = TestConfiguration.SpecCertificate, [KeyProperty] = TestConfiguration.SpecKey }));
        Assert.Null(result.Error);
        Assert.NotNull(result.Configuration);
    }

    public void RequiresCertificateAndKeyToExist(string? sslListen)
    {
        var result = TestConfiguration.Load(overrides: With(sslListen, new() { [CertificateProperty] = "/path/cert.pem", [KeyProperty] = "/path/cert_key.pem" }));
        Assert.Equal(2, result.Errors.Length);
        Assert.Contains(CertificateProperty + ": failed loading certificate from /path/cert.pem", result.Errors);
        Assert.Contains(KeyProperty + ": failed loading key from /path/cert_key.pem", result.Errors);
        Assert.Null(result.Configuration);

        result = TestConfiguration.Load(overrides: With(sslListen, new() { [CertificateProperty] = TestConfiguration.SpecCertificate, [KeyProperty] = "/path/cert_key.pem" }));
        Assert.Single(result.Errors);
        Assert.Contains(KeyProperty + ": failed loading key from /path/cert_key.pem", result.Errors);
        Assert.Null(result.Configuration);
    }

    public void ResolvesCertificateAndKeyToAbsolutePaths(string? sslListen)
    {
        var configuration = TestConfiguration.LoadValid(overrides: With(sslListen, new() { [CertificateProperty] = TestConfiguration.SpecCertificate, [KeyProperty] = TestConfiguration.SpecKey }));
        var pair = select(configuration);

        Assert.NotEmpty(pair.Certificates);
        Assert.All(pair.Certificates, static path => Assert.StartsWith("/", path, StringComparison.Ordinal));
        Assert.All(pair.Keys, static path => Assert.StartsWith("/", path, StringComparison.Ordinal));
    }

    private Dictionary<string, ConfigurationValue> With(string? sslListen, Dictionary<string, ConfigurationValue> overrides)
    {
        if (sslListen is not null)
        {
            overrides[listenProperty] = sslListen;
        }

        return overrides;
    }
}
