using WoodRun.Configuration.Tests.Support;

namespace WoodRun.Configuration.Tests.WoodRunSpecific;

public sealed class InlineMaterialTests
{
    [Fact]
    public void Load_RejectsBase64ThatIsNotACertificate()
    {
        var result = TestConfiguration.Load(overrides: new()
        {
            ["ssl_cert"] = TestConfiguration.Base64("not a certificate"),
            ["ssl_cert_key"] = TestConfiguration.SpecKey,
        });

        Assert.Equal(["ssl_cert: failed loading certificate from not a certificate"], result.Errors);
    }

    [Fact]
    public void Load_RejectsACertificateGivenAsKey()
    {
        var certificate = TestConfiguration.Pem("cert.pem");

        var result = TestConfiguration.Load(overrides: new()
        {
            ["ssl_cert"] = TestConfiguration.SpecCertificate,
            ["ssl_cert_key"] = TestConfiguration.Base64(certificate),
        });

        Assert.Equal(["ssl_cert_key: failed loading key from " + certificate], result.Errors);
    }

    [Fact]
    public void Load_AcceptsInlineDhParameters()
    {
        var result = TestConfiguration.Load(overrides: new()
        {
            ["ssl_cipher_suite"] = "custom",
            ["ssl_dhparam"] = TestConfiguration.Base64(TestConfiguration.Pem("dhparam.pem")),
        });

        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Load_AcceptsPredefinedDhGroups()
    {
        var result = TestConfiguration.Load(overrides: new() { ["ssl_cipher_suite"] = "custom", ["ssl_dhparam"] = "ffdhe4096" });

        Assert.Empty(result.Errors);
    }
}
