using WoodRun.Configuration.Tests.Support;

namespace WoodRun.Configuration.Tests.Ssl;

public sealed class SslClientTests
{
    [Fact]
    public void Load_RequiresBothCertificateAndKey()
    {
        var result = TestConfiguration.Load(overrides: new() { ["client_ssl"] = true, ["client_ssl_cert"] = "/path/cert.pem" });
        Assert.Equal("client_ssl_cert_key must be specified", result.Error);
        Assert.Null(result.Configuration);

        result = TestConfiguration.Load(overrides: new() { ["client_ssl"] = true, ["client_ssl_cert_key"] = "/path/key.pem" });
        Assert.Equal("client_ssl_cert must be specified", result.Error);
        Assert.Null(result.Configuration);

        result = TestConfiguration.Load(overrides: new()
        {
            ["client_ssl"] = true,
            ["client_ssl_cert"] = TestConfiguration.SpecCertificate,
            ["client_ssl_cert_key"] = TestConfiguration.SpecKey,
        });
        Assert.Null(result.Error);
        Assert.NotNull(result.Configuration);
    }

    [Fact]
    public void Load_RequiresCertificateAndKeyToExist()
    {
        var result = TestConfiguration.Load(overrides: new()
        {
            ["client_ssl"] = true,
            ["client_ssl_cert"] = "/path/cert.pem",
            ["client_ssl_cert_key"] = "/path/cert_key.pem",
        });
        Assert.Equal(2, result.Errors.Length);
        Assert.Contains("client_ssl_cert: failed loading certificate from /path/cert.pem", result.Errors);
        Assert.Contains("client_ssl_cert_key: failed loading key from /path/cert_key.pem", result.Errors);
        Assert.Null(result.Configuration);

        result = TestConfiguration.Load(overrides: new()
        {
            ["client_ssl"] = true,
            ["client_ssl_cert"] = TestConfiguration.SpecCertificate,
            ["client_ssl_cert_key"] = "/path/cert_key.pem",
        });
        Assert.Single(result.Errors);
        Assert.Contains("client_ssl_cert_key: failed loading key from /path/cert_key.pem", result.Errors);
        Assert.Null(result.Configuration);
    }

    [Fact]
    public void Load_ResolvesCertificateAndKeyToAbsolutePaths()
    {
        var configuration = TestConfiguration.LoadValid(overrides: new()
        {
            ["client_ssl"] = true,
            ["client_ssl_cert"] = TestConfiguration.SpecCertificate,
            ["client_ssl_cert_key"] = TestConfiguration.SpecKey,
        });

        Assert.StartsWith("/", configuration.Tls.ClientCertificate, StringComparison.Ordinal);
        Assert.StartsWith("/", configuration.Tls.ClientCertificateKey, StringComparison.Ordinal);
    }
}
