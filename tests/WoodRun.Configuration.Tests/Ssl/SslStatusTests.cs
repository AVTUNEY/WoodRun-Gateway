using WoodRun.Configuration.Tests.Support;

namespace WoodRun.Configuration.Tests.Ssl;

public sealed class SslStatusTests
{
    private const string SslListen = "127.0.0.1:123 ssl";

    private readonly ListenerCertificateCases _cases = new("status_listen", "status_", static configuration => configuration.Tls.Status);

    [Fact]
    public void Load_DoesNotCheckCertificateAndKey_WhenSslIsOff() => _cases.DoesNotCheckCertificateAndKey_WhenSslIsOff();

    [Fact]
    public void Load_RequiresBothCertificateAndKey() => _cases.RequiresBothCertificateAndKey(SslListen);

    [Fact]
    public void Load_RequiresCertificateAndKeyToExist() => _cases.RequiresCertificateAndKeyToExist(SslListen);

    [Fact]
    public void Load_ResolvesCertificateAndKeyToAbsolutePaths() => _cases.ResolvesCertificateAndKeyToAbsolutePaths(SslListen);

    [Fact]
    public void Load_SupportsHttp2()
    {
        var configuration = TestConfiguration.LoadValid(overrides: new() { ["status_listen"] = "127.0.0.1:123 ssl http2" });

        Assert.Equal(["127.0.0.1:123 ssl http2"], configuration.List("status_listen"));
        Assert.True(configuration.Listeners.Status[0].Http2);
    }
}
