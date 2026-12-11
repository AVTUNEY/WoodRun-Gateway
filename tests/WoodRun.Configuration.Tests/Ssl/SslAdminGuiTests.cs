namespace WoodRun.Configuration.Tests.Ssl;

public sealed class SslAdminGuiTests
{
    private readonly ListenerCertificateCases _cases = new("admin_gui_listen", "admin_gui_", static configuration => configuration.Tls.AdminGui);

    [Fact]
    public void Load_DoesNotCheckCertificateAndKey_WhenSslIsOff() => _cases.DoesNotCheckCertificateAndKey_WhenSslIsOff();

    [Fact]
    public void Load_RequiresBothCertificateAndKey() => _cases.RequiresBothCertificateAndKey(null);

    [Fact]
    public void Load_RequiresCertificateAndKeyToExist() => _cases.RequiresCertificateAndKeyToExist(null);

    [Fact]
    public void Load_ResolvesCertificateAndKeyToAbsolutePaths() => _cases.ResolvesCertificateAndKeyToAbsolutePaths(null);
}
