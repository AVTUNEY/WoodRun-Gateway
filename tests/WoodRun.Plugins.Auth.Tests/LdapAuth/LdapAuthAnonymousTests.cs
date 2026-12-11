using System.Net;

namespace WoodRun.Plugins.Auth.Tests.LdapAuth;

public sealed class LdapAuthAnonymousTests(LdapAccessFixture fixture) : IClassFixture<LdapAccessFixture>
{
    public static TheoryData<string> Strategies => LdapStrategyGateways.Strategies;

    [Theory(DisplayName = "Plugin: ldap-auth (access) config.anonymous works with right credentials and anonymous")]
    [MemberData(nameof(Strategies))]
    public async Task Right_credentials_and_anonymous(string strategy)
    {
        var response = await GetAsync(strategy, "ldap3.test", ("authorization", LdapProxyClient.Ldap("einstein:" + LdapTestServer.Password)));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal("einstein", response.RequestHeader("x-credential-identifier"));
        Assert.Null(response.RequestHeader("x-anonymous-username"));
    }

    [Theory(DisplayName = "Plugin: ldap-auth (access) config.anonymous works with wrong credentials and anonymous")]
    [MemberData(nameof(Strategies))]
    public async Task Wrong_credentials_and_anonymous(string strategy)
    {
        var response = await GetAsync(strategy, "ldap3.test");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal("true", response.RequestHeader("x-anonymous-consumer"));
        Assert.Equal("no-body", response.RequestHeader("x-consumer-username"));
        Assert.Null(response.RequestHeader("x-credential-identifier"));
    }

    [Theory(DisplayName = "Plugin: ldap-auth (access) config.anonymous works with wrong credentials and username in anonymous")]
    [MemberData(nameof(Strategies))]
    public async Task Wrong_credentials_and_username_in_anonymous(string strategy)
    {
        var response = await GetAsync(strategy, "ldap7.test");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal("true", response.RequestHeader("x-anonymous-consumer"));
        Assert.Equal("no-body", response.RequestHeader("x-consumer-username"));
    }

    [Theory(DisplayName = "Plugin: ldap-auth (access) config.anonymous errors when anonymous user doesn't exist")]
    [MemberData(nameof(Strategies))]
    public async Task Missing_anonymous_consumer(string strategy)
    {
        var response = await GetAsync(strategy, "ldap4.test");

        Assert.Equal(HttpStatusCode.InternalServerError, response.Status);
        Assert.Equal("anonymous consumer " + LdapAccessConfig.NonexistingAnonymous + " is configured but doesn't exist", response.Message);
    }

    private Task<LdapProxyResponse> GetAsync(string strategy, string host, params (string Name, string Value)[] headers) =>
        LdapProxyClient.GetAsync(fixture.Gateways.Gateway(strategy).Proxy, host, headers);
}
