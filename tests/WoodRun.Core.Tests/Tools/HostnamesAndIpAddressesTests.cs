using WoodRun.Core.Tools;

namespace WoodRun.Core.Tests.Tools;

public sealed class HostnamesAndIpAddressesTests
{
    private static readonly string[] _validHostnames =
    [
        "hello.com", "hello.fr", "test.hello.com", "1991.io", "hello.COM", "HELLO.com", "123helloWORLD.com", "example.123",
        "example-api.com", "hello.abcd", "example_api.com", "localhost", "example.", "3B-ww4c5e180e575a65lsy2b",
        "-with-SUPER-MONKEYS-pc58ag80a8qai00g7n9n", "Hello-Another-Way--fc4qua05auwb3674vfr0b", "2-u9tlzr9756bt3uc0v",
        "MajiKoi5-783gue6qz075azm5e", "de-jg4avhby1noc0d", "d9juau41awczczp",
    ];

    private static readonly string[] _invalidHostnames =
        ["/example", ".example", "exam;ple", "example.com/org", "example-.org", "example.org-", "hello..example.com", "hello-.example.com"];

    [Fact(DisplayName = "checks valid IPv4 address types")]
    public void Checks_valid_ipv4_address_types()
    {
        foreach (var address in new[] { "123.123.123.123", "1.2.3.4", "1.2.3.4:80" })
        {
            Assert.Equal(HostnameType.Ipv4, HostAddresses.GetHostnameType(address));
        }
    }

    [Fact(DisplayName = "checks valid IPv6 address types")]
    public void Checks_valid_ipv6_address_types()
    {
        foreach (var address in new[] { "::1", "2345::6789", "0001:0001:0001:0001:0001:0001:0001:0001", "[2345::6789]:80" })
        {
            Assert.Equal(HostnameType.Ipv6, HostAddresses.GetHostnameType(address));
        }
    }

    [Fact(DisplayName = "normalizes IPv4 address types")]
    public void Normalizes_ipv4_address_types()
    {
        Assert.Equal(("123.123.123.123", (int?)null), Ipv4("123.123.123.123"));
        Assert.Equal(("123.123.123.123", (int?)80), Ipv4("123.123.123.123:80"));
        Assert.Equal(("1.1.1.1", (int?)null), Ipv4("1.1.1.1"));
        Assert.Equal(("1.1.1.1", (int?)80), Ipv4("001.001.001.001:00080"));
    }

    [Fact(DisplayName = "fails normalizing bad IPv4 address types")]
    public void Fails_normalizing_bad_ipv4_address_types()
    {
        foreach (var address in new[] { "123.123:80", "123.123.123.999", "123.123.123.123:80a", "123.123.123.123.123:80", "localhost:80", "[::1]:80", "123.123.123.123:99999" })
        {
            Assert.Null(HostAddresses.NormalizeIpv4(address).Host);
        }
    }

    [Fact(DisplayName = "normalizes IPv6 address types")]
    public void Normalizes_ipv6_address_types()
    {
        const string loopback = "0000:0000:0000:0000:0000:0000:0000:0001";
        Assert.Equal((loopback, (int?)null), Ipv6("::1"));
        Assert.Equal((loopback, (int?)null), Ipv6("[::1]"));
        Assert.Equal((loopback, (int?)80), Ipv6("[::1]:80"));
        Assert.Equal((loopback, (int?)80), Ipv6("[0000:0000:0000:0000:0000:0000:0000:0001]:80"));
    }

    [Fact(DisplayName = "fails normalizing bad IPv6 address types")]
    public void Fails_normalizing_bad_ipv6_address_types()
    {
        foreach (var address in new[] { "123.123.123.123", "localhost:80", "::x", "[::x]:80", "[::1]:80a", "1", "[::1]:99999" })
        {
            Assert.Null(Ipv6(address).Host);
        }
    }

    [Fact(DisplayName = "validates hostnames")]
    public void Validates_hostnames()
    {
        foreach (var name in _validHostnames)
        {
            Assert.Equal(name, HostAddresses.CheckHostname(name).Host);
            Assert.Equal((name, (int?)80), Hostname(name + ":80"));
            Assert.Null(HostAddresses.CheckHostname(name + ":xx").Host);
            Assert.Null(HostAddresses.CheckHostname(name + ":99999").Host);
        }

        foreach (var name in _invalidHostnames)
        {
            Assert.Null(HostAddresses.CheckHostname(name).Host);
            Assert.Null(HostAddresses.CheckHostname(name + ":80").Host);
        }
    }

    [Fact(DisplayName = "validates addresses")]
    public void Validates_addresses()
    {
        Assert.Equal(new NormalizedHost(HostnameType.Ipv4, "1.2.3.4", 80), HostAddresses.Normalize("1.2.3.4:80").Host);
        Assert.Equal(new NormalizedHost(HostnameType.Ipv4, "1.2.3.4", null), HostAddresses.Normalize("1.2.3.4").Host);
        Assert.Equal(new NormalizedHost(HostnameType.Ipv6, "0000:0000:0000:0000:0000:0000:0000:0001", 80), HostAddresses.Normalize("[::1]:80").Host);
        Assert.Equal(new NormalizedHost(HostnameType.Ipv6, "0000:0000:0000:0000:0000:0000:0000:0001", null), HostAddresses.Normalize("::1").Host);
        Assert.Equal(new NormalizedHost(HostnameType.Name, "localhost", 80), HostAddresses.Normalize("localhost:80").Host);
        Assert.Equal(new NormalizedHost(HostnameType.Name, "mashape.test", null), HostAddresses.Normalize("mashape.test").Host);

        foreach (var address in new[] { "1.2.3.4:8x0", "1.2.3.400", "[::1]:8x0", ":x:1", "localhost:8x0", "mashape..test" })
        {
            Assert.False(HostAddresses.Normalize(address).IsValid, address);
        }
    }

    [Fact(DisplayName = "validates IP addresses with is_valid_ip")]
    public void Validates_ip_addresses_with_is_valid_ip()
    {
        foreach (var ip in new[] { "127.0.0.1", "192.168.1.1", "10.0.0.1", "255.255.255.255", "0.0.0.0", "::1", "2001:0db8:85a3:0000:0000:8a2e:0370:7334", "2001:db8::1", "fe80::" })
        {
            Assert.True(IpAddresses.IsValidIp(ip), ip);
        }

        string?[] invalid =
        [
            "256.1.1.1", "1.2.3", "1.2.3.4.5", "not-an-ip", "localhost", "example.com", null, "", "1.2.3.4:80", "[::1]:80",
            "1.2.3.4; DROP TABLE", "../../../etc/passwd", "1.2.3.4\n5.6.7.8",
        ];
        foreach (var ip in invalid)
        {
            Assert.False(IpAddresses.IsValidIp(ip), ip);
        }
    }

    private static (string? Host, int? Port) Ipv4(string address)
    {
        var (host, port, _) = HostAddresses.NormalizeIpv4(address);
        return (host, port);
    }

    private static (string? Host, int? Port) Ipv6(string address)
    {
        var (host, port, _) = HostAddresses.NormalizeIpv6(address);
        return (host, port);
    }

    private static (string? Host, int? Port) Hostname(string address)
    {
        var (host, port, _) = HostAddresses.CheckHostname(address);
        return (host, port);
    }
}
