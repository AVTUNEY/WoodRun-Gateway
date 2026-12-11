using System.Net;

namespace WoodRun.Plugins.Auth.Tests.LdapAuth;

public sealed class LdapAuthMultipleAuthTests(LdapMultipleAuthFixture fixture) : IClassFixture<LdapMultipleAuthFixture>
{
    private static readonly (string, string) _apiKey = ("apikey", "Mouse");
    private static readonly (string, string) _ldap = ("Authorization", LdapProxyClient.Ldap("einstein:" + LdapTestServer.Password));

    public static TheoryData<string> Strategies => LdapStrategyGateways.Strategies;

    [Theory(DisplayName = "Plugin: ldap-auth (access) multiple auth without anonymous, logical AND passes with all credentials provided")]
    [MemberData(nameof(Strategies))]
    public async Task And_passes_with_all_credentials(string strategy)
    {
        var response = await GetAsync(strategy, "logical-and.test", _apiKey, _ldap);

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Null(response.RequestHeader("x-anonymous-consumer"));
    }

    [Theory(DisplayName = "Plugin: ldap-auth (access) multiple auth without anonymous, logical AND fails 401, with only the first credential provided")]
    [MemberData(nameof(Strategies))]
    public async Task And_fails_with_only_the_first_credential(string strategy)
    {
        var response = await GetAsync(strategy, "logical-and.test", _apiKey);

        Assert.Equal(HttpStatusCode.Unauthorized, response.Status);
        Assert.Equal("LDAP", response.WwwAuthenticate);
    }

    [Theory(DisplayName = "Plugin: ldap-auth (access) multiple auth without anonymous, logical AND fails 401, with only the second credential provided")]
    [MemberData(nameof(Strategies))]
    public async Task And_fails_with_only_the_second_credential(string strategy)
    {
        var response = await GetAsync(strategy, "logical-and.test", _ldap);

        Assert.Equal(HttpStatusCode.Unauthorized, response.Status);
        Assert.Equal("Key", response.WwwAuthenticate);
    }

    [Theory(DisplayName = "Plugin: ldap-auth (access) multiple auth without anonymous, logical AND fails 401, with no credential provided")]
    [MemberData(nameof(Strategies))]
    public async Task And_fails_with_no_credential(string strategy)
    {
        var response = await GetAsync(strategy, "logical-and.test");

        Assert.Equal(HttpStatusCode.Unauthorized, response.Status);
        Assert.Equal("Key", response.WwwAuthenticate);
    }

    [Theory(DisplayName = "Plugin: ldap-auth (access) multiple auth with anonymous, logical OR passes with all credentials provided")]
    [MemberData(nameof(Strategies))]
    public async Task Or_passes_with_all_credentials(string strategy)
    {
        var response = await GetAsync(strategy, "logical-or.test", _apiKey, _ldap);

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Null(response.RequestHeader("x-anonymous-consumer"));
        Assert.NotEqual(LdapMultipleAuthConfig.AnonymousId, response.RequestHeader("x-consumer-id"));
        Assert.Equal(LdapMultipleAuthConfig.UserId, response.RequestHeader("x-consumer-id"));
        Assert.Equal(LdapMultipleAuthConfig.KeyAuthId, response.RequestHeader("x-credential-identifier"));
    }

    [Theory(DisplayName = "Plugin: ldap-auth (access) multiple auth with anonymous, logical OR passes with only the first credential provided")]
    [MemberData(nameof(Strategies))]
    public async Task Or_passes_with_only_the_first_credential(string strategy)
    {
        var response = await GetAsync(strategy, "logical-or.test", _apiKey);

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Null(response.RequestHeader("x-anonymous-consumer"));
        Assert.NotEqual(LdapMultipleAuthConfig.AnonymousId, response.RequestHeader("x-consumer-id"));
        Assert.Equal(LdapMultipleAuthConfig.UserId, response.RequestHeader("x-consumer-id"));
        Assert.Equal(LdapMultipleAuthConfig.KeyAuthId, response.RequestHeader("x-credential-identifier"));
    }

    [Theory(DisplayName = "Plugin: ldap-auth (access) multiple auth with anonymous, logical OR passes with only the second credential provided")]
    [MemberData(nameof(Strategies))]
    public async Task Or_passes_with_only_the_second_credential(string strategy)
    {
        var response = await GetAsync(strategy, "logical-or.test", _ldap);

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Null(response.RequestHeader("x-anonymous-consumer"));
        Assert.Equal("einstein", response.RequestHeader("x-credential-identifier"));
    }

    [Theory(DisplayName = "Plugin: ldap-auth (access) multiple auth with anonymous, logical OR passes with no credential provided")]
    [MemberData(nameof(Strategies))]
    public async Task Or_passes_with_no_credential(string strategy)
    {
        var response = await GetAsync(strategy, "logical-or.test");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.NotNull(response.RequestHeader("x-anonymous-consumer"));
        Assert.Equal(LdapMultipleAuthConfig.AnonymousId, response.RequestHeader("x-consumer-id"));
        Assert.Null(response.RequestHeader("x-credential-identifier"));
    }

    private Task<LdapProxyResponse> GetAsync(string strategy, string host, params (string Name, string Value)[] headers) =>
        LdapProxyClient.GetAsync(fixture.Gateways.Gateway(strategy).Proxy, host, headers);
}
