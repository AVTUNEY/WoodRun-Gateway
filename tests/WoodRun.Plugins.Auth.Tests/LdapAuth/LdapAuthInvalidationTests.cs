using System.Net;

namespace WoodRun.Plugins.Auth.Tests.LdapAuth;

public sealed class LdapAuthInvalidationTests(LdapInvalidationFixture fixture) : IClassFixture<LdapInvalidationFixture>
{
    private const string Host = "ldapauth.test";
    private const string WrongPassword = "wrongpassword";

    public static TheoryData<string> Strategies => LdapStrategyGateways.Strategies;

    [Theory(DisplayName = "Plugin: ldap-auth (invalidation) authenticated LDAP user get cached should cache invalid credential")]
    [MemberData(nameof(Strategies))]
    public async Task Caches_invalid_credential(string strategy)
    {
        var response = await GetAsync(strategy, WrongPassword);

        Assert.Equal(HttpStatusCode.Unauthorized, response.Status);
        Assert.True(Cache(strategy).Contains(Key(WrongPassword)));
    }

    [Theory(DisplayName = "Plugin: ldap-auth (invalidation) authenticated LDAP user get cached should invalidate negative cache once ttl expires")]
    [MemberData(nameof(Strategies))]
    public async Task Invalidates_invalid_credential_after_ttl(string strategy)
    {
        await GetAsync(strategy, WrongPassword);
        Assert.True(Cache(strategy).Contains(Key(WrongPassword)));

        fixture.Gateways.Time.Advance(TimeSpan.FromSeconds(LdapInvalidationFixture.CacheTtl));

        Assert.False(Cache(strategy).Contains(Key(WrongPassword)));
    }

    [Theory(DisplayName = "Plugin: ldap-auth (invalidation) authenticated LDAP user get cached should cache valid credential")]
    [MemberData(nameof(Strategies))]
    public async Task Caches_valid_credential(string strategy)
    {
        var response = await GetAsync(strategy, LdapTestServer.Password);

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.True(Cache(strategy).Contains(Key(LdapTestServer.Password)));
    }

    [Theory(DisplayName = "Plugin: ldap-auth (invalidation) authenticated LDAP user get cached should invalidate cache once ttl expires")]
    [MemberData(nameof(Strategies))]
    public async Task Invalidates_valid_credential_after_ttl(string strategy)
    {
        await GetAsync(strategy, LdapTestServer.Password);
        var binds = fixture.Gateways.Server.Binds;
        await GetAsync(strategy, LdapTestServer.Password);
        Assert.Equal(binds, fixture.Gateways.Server.Binds);

        fixture.Gateways.Time.Advance(TimeSpan.FromSeconds(LdapInvalidationFixture.CacheTtl));

        Assert.False(Cache(strategy).Contains(Key(LdapTestServer.Password)));
        Assert.Equal(HttpStatusCode.OK, (await GetAsync(strategy, LdapTestServer.Password)).Status);
        Assert.Equal(binds + 1, fixture.Gateways.Server.Binds);
    }

    private WoodRun.Plugins.Auth.LdapAuth.LdapAuthCache Cache(string strategy) => fixture.Gateways.Gateway(strategy).Cache;

    private string Key(string password) =>
        LdapCacheKeys.For("127.0.0.1", fixture.Gateways.Server.Port, LdapTestServer.BaseDn, "cn", LdapInvalidationFixture.CacheTtl, "einstein", password);

    private Task<LdapProxyResponse> GetAsync(string strategy, string password) =>
        LdapProxyClient.GetAsync(fixture.Gateways.Gateway(strategy).Proxy, Host, ("authorization", LdapProxyClient.Ldap("einstein:" + password)));
}
