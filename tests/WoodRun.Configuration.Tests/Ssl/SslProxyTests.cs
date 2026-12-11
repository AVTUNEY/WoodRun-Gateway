using WoodRun.Configuration.Tests.Support;

namespace WoodRun.Configuration.Tests.Ssl;

public sealed class SslProxyTests
{
    [Fact]
    public void Load_DoesNotCheckCertificateAndKey_WhenSslIsOff()
    {
        var result = TestConfiguration.Load(overrides: new() { ["proxy_listen"] = "127.0.0.1:123", ["ssl_cert"] = "/path/cert.pem" });
        Assert.Null(result.Error);
        Assert.NotNull(result.Configuration);

        result = TestConfiguration.Load(overrides: new() { ["proxy_listen"] = "ssl:23", ["proxy_ssl_cert"] = "/path/cert.pem" });
        Assert.Null(result.Error);
        Assert.NotNull(result.Configuration);
    }

    [Fact]
    public void Load_RequiresBothCertificateAndKey()
    {
        var result = TestConfiguration.Load(overrides: new() { ["ssl_cert"] = "/path/cert.pem" });
        Assert.Equal("ssl_cert_key must be specified", result.Error);
        Assert.Null(result.Configuration);

        result = TestConfiguration.Load(overrides: new() { ["ssl_cert_key"] = "/path/key.pem" });
        Assert.Equal("ssl_cert must be specified", result.Error);
        Assert.Null(result.Configuration);

        result = TestConfiguration.Load(overrides: new() { ["ssl_cert"] = TestConfiguration.SpecCertificate, ["ssl_cert_key"] = TestConfiguration.SpecKey });
        Assert.Null(result.Error);
        Assert.NotNull(result.Configuration);
    }

    [Fact]
    public void Load_RequiresCertificateAndKeyToExist()
    {
        var result = TestConfiguration.Load(overrides: new() { ["ssl_cert"] = "/path/cert.pem", ["ssl_cert_key"] = "/path/cert_key.pem" });
        Assert.Equal(2, result.Errors.Length);
        Assert.Contains("ssl_cert: failed loading certificate from /path/cert.pem", result.Errors);
        Assert.Contains("ssl_cert_key: failed loading key from /path/cert_key.pem", result.Errors);
        Assert.Null(result.Configuration);

        result = TestConfiguration.Load(overrides: new() { ["ssl_cert"] = TestConfiguration.SpecCertificate, ["ssl_cert_key"] = "/path/cert_key.pem" });
        Assert.Single(result.Errors);
        Assert.Contains("ssl_cert_key: failed loading key from /path/cert_key.pem", result.Errors);
        Assert.Null(result.Configuration);
    }

    [Fact]
    public void Load_RequiresTheDhParamFileToExist()
    {
        var result = TestConfiguration.Load(overrides: new() { ["ssl_cipher_suite"] = "custom", ["ssl_dhparam"] = "/path/dhparam.pem" });
        Assert.Single(result.Errors);
        Assert.Contains("ssl_dhparam: failed loading certificate from /path/dhparam.pem", result.Errors);
        Assert.Null(result.Configuration);

        result = TestConfiguration.Load(overrides: new()
        {
            ["ssl_cipher_suite"] = "custom",
            ["nginx_http_ssl_dhparam"] = "/path/dhparam-http.pem",
            ["nginx_stream_ssl_dhparam"] = "/path/dhparam-stream.pem",
        });
        Assert.Equal(2, result.Errors.Length);
        Assert.Contains("nginx_http_ssl_dhparam: no such file at /path/dhparam-http.pem", result.Errors);
        Assert.Contains("nginx_stream_ssl_dhparam: no such file at /path/dhparam-stream.pem", result.Errors);
        Assert.Null(result.Configuration);
    }

    [Fact]
    public void Load_RequiresTheTrustedCaCertificateFileToExist()
    {
        var result = TestConfiguration.Load(overrides: new() { ["lua_ssl_trusted_certificate"] = "/path/cert.pem" });

        Assert.Single(result.Errors);
        Assert.Contains("lua_ssl_trusted_certificate: failed loading certificate from /path/cert.pem", result.Errors);
        Assert.Null(result.Configuration);
    }

    [Fact]
    public void Load_AcceptsSeveralTrustedCaCertificates()
    {
        var result = TestConfiguration.Load(overrides: new()
        {
            ["lua_ssl_trusted_certificate"] = TestConfiguration.SpecCertificate + "," + TestConfiguration.ClusteringCertificate,
        });

        Assert.Empty(result.Errors);
        Assert.Equal([TestConfiguration.Absolute(TestConfiguration.SpecCertificate), TestConfiguration.Absolute(TestConfiguration.ClusteringCertificate)], result.Configuration!.Tls.TrustedCertificates);
        Assert.Contains(".ca_combined", result.Configuration.Tls.TrustedCertificatesCombined, StringComparison.Ordinal);
    }

    [Fact]
    public void Load_ExpandsTheSystemTrustedCertificateBundle()
    {
        const string SystemBundle = "/etc/ssl/certs/ca-certificates.crt";
        var fileSystem = TestConfiguration.CreateFileSystem().AddFile(SystemBundle);

        var configuration = TestConfiguration.LoadValid(overrides: new() { ["lua_ssl_trusted_certificate"] = "system" }, fileSystem: fileSystem);
        Assert.Equal([SystemBundle], configuration.Tls.TrustedCertificates);
        Assert.Contains(".ca_combined", configuration.Tls.TrustedCertificatesCombined, StringComparison.Ordinal);

        configuration = TestConfiguration.LoadValid(overrides: [], fileSystem: fileSystem);
        Assert.Equal([SystemBundle], configuration.Tls.TrustedCertificates);
        Assert.Contains(".ca_combined", configuration.Tls.TrustedCertificatesCombined, StringComparison.Ordinal);
    }

    [Fact]
    public void Load_DoesNotFail_WhenTheHostHasNoSystemCertificates()
    {
        var result = TestConfiguration.Load(overrides: new() { ["lua_ssl_trusted_certificate"] = "system" });

        Assert.Empty(result.Errors);
        Assert.Empty(result.Configuration!.Tls.TrustedCertificates);
    }

    [Fact]
    public void Load_ResolvesCertificateAndKeyToAbsolutePaths()
    {
        var configuration = TestConfiguration.LoadValid(overrides: new() { ["ssl_cert"] = TestConfiguration.SpecCertificate, ["ssl_cert_key"] = TestConfiguration.SpecKey });

        Assert.All(configuration.Tls.Proxy.Certificates, static path => Assert.StartsWith("/", path, StringComparison.Ordinal));
        Assert.All(configuration.Tls.Proxy.Keys, static path => Assert.StartsWith("/", path, StringComparison.Ordinal));
    }
}
