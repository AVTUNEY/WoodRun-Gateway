using WoodRun.Plugins.Traffic.Acme;

namespace WoodRun.Plugins.Traffic.Tests.Acme;

public sealed class AcmeDomainsTests
{
    private static readonly AcmeDomains _domains = AcmeDomains.Build(["acme.noatld", "*.subdomain.acme.noatld"]);

    [Theory(DisplayName = "the domain matcher accepts plain domains and escaped wildcard suffixes")]
    [InlineData("acme.noatld", true)]
    [InlineData("a.subdomain.acme.noatld", true)]
    [InlineData("a.b.subdomain.acme.noatld", true)]
    [InlineData("asdsubdomain.acme.noatld", false)]
    [InlineData("notacme.noatld", false)]
    public void Matches_domains(string host, bool expected) => Assert.Equal(expected, _domains.Matches(host));

    [Fact(DisplayName = "no configured domains matches nothing")]
    public void Matches_nothing_without_domains() => Assert.False(AcmeDomains.Build(null).Matches("acme.noatld"));

    [Theory(DisplayName = "IPv4 hosts are refused only when enable_ipv4_common_name is false")]
    [InlineData("10.42.0.42", true, true)]
    [InlineData("10.42.0.42", false, false)]
    [InlineData("10.42.0", false, true)]
    [InlineData("1.2.3.4.5", false, true)]
    public void Checks_ipv4_hosts(string host, bool enableIpv4, bool expected)
    {
        var config = new AcmeConfig { AllowAnyDomain = true, EnableIpv4CommonName = enableIpv4 };

        Assert.Equal(expected, AcmeDomains.Build(null).Allows(config, host));
    }
}
