using WoodRun.Configuration.Tests.Support;

namespace WoodRun.Configuration.Tests.Ssl;

public sealed class SslProxyCipherTests
{
    private const string IntermediateCiphers =
        "ECDHE-ECDSA-AES128-GCM-SHA256:ECDHE-RSA-AES128-GCM-SHA256:ECDHE-ECDSA-AES256-GCM-SHA384:ECDHE-RSA-AES256-GCM-SHA384:"
        + "ECDHE-ECDSA-CHACHA20-POLY1305:ECDHE-RSA-CHACHA20-POLY1305:DHE-RSA-AES128-GCM-SHA256:DHE-RSA-AES256-GCM-SHA384:"
        + "DHE-RSA-CHACHA20-POLY1305";

    [Fact]
    public void Load_DefinesCiphersByDefault()
    {
        var result = TestConfiguration.Load(overrides: []);

        Assert.Null(result.Error);
        Assert.Equal(IntermediateCiphers, result.Configuration!.Tls.Ciphers);
    }

    [Fact]
    public void Load_DefinesCiphersForTheOldSuite()
    {
        var result = TestConfiguration.Load(overrides: new() { ["ssl_cipher_suite"] = "old" });

        Assert.Null(result.Error);
        Assert.Contains(":", result.Configuration!.Tls.Ciphers, StringComparison.Ordinal);
    }

    [Fact]
    public void Load_RejectsAnUnknownCipherSuite()
    {
        var result = TestConfiguration.Load(overrides: new() { ["ssl_cipher_suite"] = "foo" });

        Assert.Null(result.Configuration);
        Assert.Single(result.Errors);
        Assert.Contains("Undefined cipher suite foo", result.Errors[0], StringComparison.Ordinal);
    }

    [Fact]
    public void Load_KeepsConfiguredCiphers_WhenTheSuiteIsCustom()
    {
        var result = TestConfiguration.Load(overrides: new() { ["ssl_cipher_suite"] = "custom", ["ssl_ciphers"] = "foo:bar" });

        Assert.Null(result.Error);
        Assert.Equal("foo:bar", result.Configuration!.Tls.Ciphers);
    }

    [Fact]
    public void Load_LeavesCiphersUnset_WhenTheSuiteIsCustomAndNoCiphersAreGiven()
    {
        var result = TestConfiguration.Load(overrides: new() { ["ssl_cipher_suite"] = "custom" });

        Assert.Null(result.Error);
        Assert.Null(result.Configuration!.Tls.Ciphers);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("intermediate")]
    public void Load_DefinesDhParam_ForTheIntermediateSuite(string? suite)
    {
        var configuration = TestConfiguration.LoadValid(overrides: suite is null ? [] : new() { ["ssl_cipher_suite"] = suite });

        Assert.Equal("ffdhe2048", configuration.Text("nginx_http_ssl_dhparam"));
        Assert.Equal("ffdhe2048", configuration.Text("nginx_stream_ssl_dhparam"));
    }

    [Theory]
    [InlineData("modern")]
    [InlineData("old")]
    public void Load_DoesNotDefineDhParam_ForModernAndOldSuites(string suite)
    {
        var configuration = TestConfiguration.LoadValid(overrides: new() { ["ssl_cipher_suite"] = suite });

        Assert.Null(configuration.Text("nginx_http_ssl_dhparam"));
        Assert.Null(configuration.Text("nginx_stream_ssl_dhparam"));
    }
}
