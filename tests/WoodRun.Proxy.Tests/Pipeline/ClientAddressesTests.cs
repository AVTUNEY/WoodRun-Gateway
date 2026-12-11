using System.Net;
using Microsoft.AspNetCore.Http;
using WoodRun.Proxy.Pipeline;

namespace WoodRun.Proxy.Tests.Pipeline;

public sealed class ClientAddressesTests
{
    private static readonly ProxyOptions _untrusting = new() { ServerToken = "woodrun/test" };

    [Fact]
    public void Untrusted_connections_keep_their_own_address() =>
        Assert.Equal(IPAddress.Parse("10.0.0.9"), ClientAddresses.Client(Context("10.0.0.9", ("X-Real-IP", "1.2.3.4")), _untrusting));

    [Fact]
    public void Trusted_connections_use_the_real_ip_header() =>
        Assert.Equal(IPAddress.Parse("1.2.3.4"), ClientAddresses.Client(Context("10.0.0.9", ("X-Real-IP", "1.2.3.4")), Trusting("X-Real-IP", recursive: false)));

    [Fact]
    public void Forwarded_for_without_recursion_takes_the_last_entry() =>
        Assert.Equal(IPAddress.Parse("10.0.0.7"), ClientAddresses.Client(Context("10.0.0.9", ("X-Forwarded-For", "1.2.3.4, 10.0.0.7")), Trusting("X-Forwarded-For", recursive: false)));

    [Fact]
    public void Forwarded_for_with_recursion_skips_trusted_hops() =>
        Assert.Equal(IPAddress.Parse("1.2.3.4"), ClientAddresses.Client(Context("10.0.0.9", ("X-Forwarded-For", "5.6.7.8, 1.2.3.4, 10.0.0.7")), Trusting("X-Forwarded-For", recursive: true)));

    [Fact]
    public void Invalid_header_values_are_ignored() =>
        Assert.Equal(IPAddress.Parse("10.0.0.9"), ClientAddresses.Client(Context("10.0.0.9", ("X-Real-IP", "not-an-ip")), Trusting("X-Real-IP", recursive: false)));

    private static ProxyOptions Trusting(string header, bool recursive) => new()
    {
        ServerToken = "woodrun/test",
        TrustedIps = [IPNetwork.Parse("10.0.0.0/8")],
        RealIpHeader = header,
        RealIpRecursive = recursive,
    };

    private static DefaultHttpContext Context(string remote, (string Name, string Value) header)
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse(remote);
        context.Request.Headers[header.Name] = header.Value;
        return context;
    }
}
