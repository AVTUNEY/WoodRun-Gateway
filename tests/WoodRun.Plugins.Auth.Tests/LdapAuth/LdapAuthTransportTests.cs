using System.Net;
using System.Net.Sockets;

namespace WoodRun.Plugins.Auth.Tests.LdapAuth;

public sealed class LdapAuthTransportTests
{
    private const string Host = "ldap.test";
    private const string UnexpectedError = "An unexpected error occurred";

    private static readonly string _valid = LdapProxyClient.Ldap("einstein:" + LdapTestServer.Password);

    [Fact]
    public async Task Authenticates_over_ldaps()
    {
        await using var server = new LdapTestServer(ldaps: true);
        await using var gateway = await StartAsync(server.Port, startTls: false, ""","ldaps":true""");

        var response = await GetAsync(gateway, ("authorization", _valid));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal(0, server.StartTlsRequests);
    }

    [Fact]
    public async Task Rejects_an_unverified_certificate_when_verify_ldap_host_is_set()
    {
        await using var server = new LdapTestServer();
        await using var gateway = await StartAsync(server.Port, startTls: true, ""","verify_ldap_host":true""");

        var first = await GetAsync(gateway, ("authorization", _valid));
        var second = await GetAsync(gateway, ("authorization", _valid));

        Assert.Equal(HttpStatusCode.Unauthorized, first.Status);
        Assert.Equal(HttpStatusCode.Unauthorized, second.Status);
        Assert.Equal(0, server.Binds);
        Assert.Equal(1, server.Connections);
    }

    [Fact]
    public async Task Answers_500_when_the_server_is_unreachable_and_caches_the_miss()
    {
        var port = UnusedPort();
        await using var gateway = await StartAsync(port, startTls: false, "");

        var first = await GetAsync(gateway, ("authorization", _valid));
        var second = await GetAsync(gateway, ("authorization", _valid));

        Assert.Equal(HttpStatusCode.InternalServerError, first.Status);
        Assert.Equal(UnexpectedError, first.Message);
        Assert.Equal(HttpStatusCode.InternalServerError, second.Status);
        Assert.True(gateway.Cache.Contains(LdapCacheKeys.For("127.0.0.1", port, LdapTestServer.BaseDn, "cn", 60, "einstein", LdapTestServer.Password)));
    }

    [Theory]
    [InlineData(false, 1, 0)]
    [InlineData(true, 1, 1)]
    public async Task Reuses_kept_alive_connections(bool startTls, int connections, int startTlsRequests)
    {
        await using var server = new LdapTestServer();
        await using var gateway = await StartAsync(server.Port, startTls, "");

        Assert.Equal(HttpStatusCode.Unauthorized, (await GetAsync(gateway, ("authorization", LdapProxyClient.Ldap("einstein:first")))).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await GetAsync(gateway, ("authorization", LdapProxyClient.Ldap("einstein:second")))).Status);
        Assert.Equal(HttpStatusCode.OK, (await GetAsync(gateway, ("authorization", _valid))).Status);

        Assert.Equal(connections, server.Connections);
        Assert.Equal(startTlsRequests, server.StartTlsRequests);
        Assert.Equal(3, server.Binds);
    }

    [Theory]
    [InlineData(false, new long[] { 1, 2 })]
    [InlineData(true, new long[] { 2, 2, 3 })]
    public async Task Numbers_messages_with_one_shared_counter(bool startTls, long[] expected)
    {
        await using var server = new LdapTestServer();
        await using var gateway = await StartAsync(server.Port, startTls, "");

        await GetAsync(gateway, ("authorization", LdapProxyClient.Ldap("einstein:first")));
        await GetAsync(gateway, ("authorization", LdapProxyClient.Ldap("einstein:second")));

        Assert.Equal(expected, server.MessageIds.ToArray());
    }

    [Fact]
    public async Task Binds_with_the_attribute_username_and_base_dn()
    {
        await using var server = new LdapTestServer();
        await using var gateway = await StartAsync(server.Port, startTls: false, "");

        await GetAsync(gateway, ("authorization", LdapProxyClient.Ldap("a,b=c:pw")));

        Assert.Equal("cn=a,b=c," + LdapTestServer.BaseDn, Assert.Single(server.BoundNames));
    }

    [Fact]
    public async Task Ignores_one_trailing_line_feed_after_the_password()
    {
        await using var server = new LdapTestServer();
        await using var gateway = await StartAsync(server.Port, startTls: false, "");

        var trailing = await GetAsync(gateway, ("authorization", LdapProxyClient.Ldap("einstein:" + LdapTestServer.Password + "\n")));
        var embedded = await GetAsync(gateway, ("authorization", LdapProxyClient.Ldap("einstein:pa\nss")));

        Assert.Equal(HttpStatusCode.OK, trailing.Status);
        Assert.Equal(HttpStatusCode.Unauthorized, embedded.Status);
        Assert.Equal(1, server.Binds);
    }

    [Fact]
    public async Task Falls_back_to_authorization_when_proxy_authorization_is_rejected()
    {
        await using var server = new LdapTestServer();
        await using var gateway = await StartAsync(server.Port, startTls: false, "");

        var response = await GetAsync(gateway, ("proxy-authorization", LdapProxyClient.Ldap("einstein:wrong")), ("authorization", _valid));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal(2, server.Binds);
    }

    [Fact]
    public async Task Treats_the_header_type_as_a_pattern()
    {
        await using var server = new LdapTestServer();
        await using var gateway = await StartAsync(server.Port, startTls: false, ""","header_type":"b.sic" """);

        var missing = await GetAsync(gateway);
        var given = await GetAsync(gateway, ("authorization", "BASIC " + LdapProxyClient.Encode("einstein:" + LdapTestServer.Password)));

        Assert.Equal("b.sic", missing.WwwAuthenticate);
        Assert.Equal(HttpStatusCode.OK, given.Status);
        Assert.Equal(1, server.Binds);
    }

    [Fact]
    public async Task Fails_requests_with_credentials_when_header_type_is_null()
    {
        await using var server = new LdapTestServer();
        await using var gateway = await StartAsync(server.Port, startTls: false, ""","header_type":null,"realm":"r" """);

        var missing = await GetAsync(gateway);
        var given = await GetAsync(gateway, ("authorization", _valid));

        Assert.Equal(HttpStatusCode.Unauthorized, missing.Status);
        Assert.Equal("nil realm=\"r\"", missing.WwwAuthenticate);
        Assert.Equal(HttpStatusCode.InternalServerError, given.Status);
    }

    [Fact]
    public async Task Fails_with_a_negative_cache_ttl()
    {
        await using var server = new LdapTestServer();
        await using var gateway = await StartAsync(server.Port, startTls: false, ""","cache_ttl":-1""");

        var response = await GetAsync(gateway, ("authorization", _valid));

        Assert.Equal(HttpStatusCode.InternalServerError, response.Status);
        Assert.Equal(0, server.Binds);
    }

    private static async Task<LdapGateway> StartAsync(int ldapPort, bool startTls, string extra)
    {
        var upstream = await LdapEchoUpstream.StartAsync();
        var config = $$"""
            {"_format_version":"3.0","services":[{"name":"echo","url":"http://127.0.0.1:{{upstream.HttpPort}}","routes":[
             {{LdapAccessConfig.Route(Host, LdapAccessConfig.Plugin(ldapPort, startTls, extra))}}]}]}
            """;
        return await LdapGateway.StartAsync(config, TimeProvider.System, upstream);
    }

    private static Task<LdapProxyResponse> GetAsync(LdapGateway gateway, params (string Name, string Value)[] headers) =>
        LdapProxyClient.GetAsync(gateway.Proxy, Host, headers);

    private static int UnusedPort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
