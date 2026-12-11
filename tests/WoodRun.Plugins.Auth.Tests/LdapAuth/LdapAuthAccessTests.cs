using System.Net;

namespace WoodRun.Plugins.Auth.Tests.LdapAuth;

public sealed class LdapAuthAccessTests(LdapAccessFixture fixture) : IClassFixture<LdapAccessFixture>
{
    private const string Password = LdapTestServer.Password;
    private const string LongPassword = "e0d91f53c566e0d91f53c566e0d91f53c566e0d91f53c566e0d91f53c566e0d91f53c566e0d91f53c566e0d91f53c566e0d91f53c566e0d91f53c566e0d91f53c566e0d91f53c566e0d91f53c566";

    public static TheoryData<string> Strategies => LdapStrategyGateways.Strategies;

    [Theory(DisplayName = "Plugin: ldap-auth (access) returns 'invalid credentials' and www-authenticate header when the credential is missing")]
    [MemberData(nameof(Strategies))]
    public async Task Missing_credential(string strategy)
    {
        var response = await GetAsync(strategy, "ldap.test");

        AssertUnauthorized(response, "LDAP");
        Assert.Equal("Unauthorized", response.Message);
    }

    [Theory(DisplayName = "Plugin: ldap-auth (access) rejects gRPC call without credentials")]
    [MemberData(nameof(Strategies))]
    public async Task Rejects_grpc_without_credentials(string strategy)
    {
        var (status, _) = await LdapProxyClient.GrpcAsync(fixture.Gateways.Gateway(strategy).Grpc);

        Assert.Equal("16", status);
    }

    [Theory(DisplayName = "Plugin: ldap-auth (access) returns 'invalid credentials' when credential value is in wrong format in authorization header")]
    [MemberData(nameof(Strategies))]
    public async Task Wrong_format_in_authorization(string strategy)
    {
        var response = await GetAsync(strategy, "ldap.test", ("authorization", "abcd"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.Status);
        Assert.Equal("Unauthorized", response.Message);
    }

    [Theory(DisplayName = "Plugin: ldap-auth (access) returns 'invalid credentials' when credential value is in wrong format in proxy-authorization header")]
    [MemberData(nameof(Strategies))]
    public async Task Wrong_format_in_proxy_authorization(string strategy)
    {
        var response = await GetAsync(strategy, "ldap.test", ("proxy-authorization", "abcd"));

        AssertUnauthorized(response, "LDAP");
        Assert.Equal("Unauthorized", response.Message);
    }

    [Theory(DisplayName = "Plugin: ldap-auth (access) returns 'invalid credentials' when credential value is missing in authorization header")]
    [MemberData(nameof(Strategies))]
    public async Task Missing_value_in_authorization(string strategy)
    {
        var response = await GetAsync(strategy, "ldap.test", ("authorization", "ldap "));

        AssertUnauthorized(response, "LDAP");
        Assert.Equal("Unauthorized", response.Message);
    }

    [Theory(DisplayName = "Plugin: ldap-auth (access) passes if credential is valid in post request")]
    [MemberData(nameof(Strategies))]
    public async Task Valid_credential_in_post(string strategy)
    {
        var response = await PostFormAsync(strategy, "ldap.test", LdapProxyClient.Ldap("einstein:" + Password));

        Assert.Equal(HttpStatusCode.OK, response.Status);
    }

    [Theory(DisplayName = "Plugin: ldap-auth (access) accepts authorized gRPC calls")]
    [MemberData(nameof(Strategies))]
    public async Task Accepts_authorized_grpc(string strategy)
    {
        var (status, body) = await LdapProxyClient.GrpcAsync(fixture.Gateways.Gateway(strategy).Grpc, ("Authorization", LdapProxyClient.Ldap("einstein:" + Password)));

        Assert.Equal("0", status);
        Assert.Contains("hello noname", body, StringComparison.Ordinal);
    }

    [Theory(DisplayName = "Plugin: ldap-auth (access) fails if credential type is invalid in post request")]
    [MemberData(nameof(Strategies))]
    public async Task Invalid_credential_type_in_post(string strategy)
    {
        var response = await PostFormAsync(strategy, "ldap.test", "invalidldap " + LdapProxyClient.Encode("einstein:" + Password));

        AssertUnauthorized(response, "LDAP");
    }

    [Theory(DisplayName = "Plugin: ldap-auth (access) passes if credential is valid and starts with space in post request")]
    [MemberData(nameof(Strategies))]
    public async Task Valid_credential_with_leading_space(string strategy)
    {
        var response = await PostAsync(strategy, "ldap.test", " ldap " + LdapProxyClient.Encode("einstein:" + Password));

        Assert.Equal(HttpStatusCode.OK, response.Status);
    }

    [Theory(DisplayName = "Plugin: ldap-auth (access) passes if signature type indicator is in caps and credential is valid in post request")]
    [MemberData(nameof(Strategies))]
    public async Task Valid_credential_with_uppercase_type(string strategy)
    {
        var response = await PostAsync(strategy, "ldap.test", "LDAP " + LdapProxyClient.Encode("einstein:" + Password));

        Assert.Equal(HttpStatusCode.OK, response.Status);
    }

    [Theory(DisplayName = "Plugin: ldap-auth (access) passes if credential is valid in get request")]
    [MemberData(nameof(Strategies))]
    public async Task Valid_credential_in_get(string strategy)
    {
        var response = await GetAsync(strategy, "ldap.test", ("authorization", LdapProxyClient.Ldap("einstein:" + Password)));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal("einstein", response.RequestHeader("x-credential-identifier"));
        Assert.Null(response.RequestHeader("x-anonymous-username"));
    }

    [Theory(DisplayName = "Plugin: ldap-auth (access) authorization fails if credential does has no password encoded in get request")]
    [MemberData(nameof(Strategies))]
    public async Task Credential_without_password(string strategy)
    {
        var response = await GetAsync(strategy, "ldap.test", ("authorization", LdapProxyClient.Ldap("einstein:")));

        AssertUnauthorized(response, "LDAP");
    }

    [Theory(DisplayName = "Plugin: ldap-auth (access) authorization fails with correct status with wrong very long password")]
    [MemberData(nameof(Strategies))]
    public async Task Wrong_very_long_password(string strategy)
    {
        var response = await GetAsync(strategy, "ldap.test", ("authorization", LdapProxyClient.Ldap("einstein:" + LongPassword)));

        AssertUnauthorized(response, "LDAP");
    }

    [Theory(DisplayName = "Plugin: ldap-auth (access) authorization fails if credential has multiple encoded usernames or passwords separated by ':' in get request")]
    [MemberData(nameof(Strategies))]
    public async Task Multiple_separators(string strategy)
    {
        var response = await GetAsync(strategy, "ldap.test", ("authorization", LdapProxyClient.Ldap("einstein:" + Password + ":another_password")));

        AssertUnauthorized(response, "LDAP");
    }

    [Theory(DisplayName = "Plugin: ldap-auth (access) does not pass if credential is invalid in get request")]
    [MemberData(nameof(Strategies))]
    public async Task Invalid_credential_in_get(string strategy)
    {
        var response = await GetAsync(strategy, "ldap.test", ("authorization", LdapProxyClient.Ldap("einstein:wrong_password")));

        AssertUnauthorized(response, "LDAP");
    }

    [Theory(DisplayName = "Plugin: ldap-auth (access) does not hide credential sent along with authorization header to upstream server")]
    [MemberData(nameof(Strategies))]
    public async Task Keeps_credential(string strategy)
    {
        var authorization = LdapProxyClient.Ldap("einstein:" + Password);
        var response = await GetAsync(strategy, "ldap.test", ("authorization", authorization));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal(authorization, response.RequestHeader("authorization"));
    }

    [Theory(DisplayName = "Plugin: ldap-auth (access) hides credential sent along with authorization header to upstream server")]
    [MemberData(nameof(Strategies))]
    public async Task Hides_credential(string strategy)
    {
        var response = await GetAsync(strategy, "ldap2.test", ("authorization", LdapProxyClient.Ldap("einstein:" + Password)));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Null(response.RequestHeader("authorization"));
    }

    [Theory(DisplayName = "Plugin: ldap-auth (access) does not pass if credential is invalid in get request and passes www-authenticate realm information")]
    [MemberData(nameof(Strategies))]
    public async Task Invalid_credential_with_realm(string strategy)
    {
        var response = await GetAsync(strategy, "ldap2.test", ("authorization", LdapProxyClient.Ldap("einstein:wrong_password")));

        AssertUnauthorized(response, "LDAP realm=\"test-ldap\"");
    }

    [Theory(DisplayName = "Plugin: ldap-auth (access) passes if custom credential type is given in post request")]
    [MemberData(nameof(Strategies))]
    public async Task Custom_credential_type(string strategy)
    {
        var response = await PostFormAsync(strategy, "ldap5.test", "basic " + LdapProxyClient.Encode("einstein:" + Password));

        Assert.Equal(HttpStatusCode.OK, response.Status);
    }

    [Theory(DisplayName = "Plugin: ldap-auth (access) injects conf.header_type in WWW-Authenticate header")]
    [MemberData(nameof(Strategies))]
    public async Task Header_type_in_challenge(string strategy)
    {
        var response = await GetAsync(strategy, "ldap5.test");

        AssertUnauthorized(response, "Basic");
        Assert.Equal("Unauthorized", response.Message);
    }

    [Theory(DisplayName = "Plugin: ldap-auth (access) injects conf.header_type in WWW-Authenticate header and realm if provided")]
    [MemberData(nameof(Strategies))]
    public async Task Header_type_and_realm_in_challenge(string strategy)
    {
        var response = await GetAsync(strategy, "ldap8.test");

        AssertUnauthorized(response, "Basic realm=\"test-ldap\"");
        Assert.Equal("Unauthorized", response.Message);
    }

    [Theory(DisplayName = "Plugin: ldap-auth (access) fails if custom credential type is invalid in post request")]
    [MemberData(nameof(Strategies))]
    public async Task Invalid_custom_credential_type(string strategy)
    {
        var response = await PostFormAsync(strategy, "ldap5.test", "invalidldap " + LdapProxyClient.Encode("einstein:" + Password));

        AssertUnauthorized(response, "Basic");
    }

    [Theory(DisplayName = "Plugin: ldap-auth (access) passes if credential is valid in get request using global plugin")]
    [MemberData(nameof(Strategies))]
    public async Task Global_plugin(string strategy)
    {
        var response = await GetAsync(strategy, "ldap6.test", ("authorization", LdapProxyClient.Ldap("einstein:" + Password)));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal("einstein", response.RequestHeader("x-credential-identifier"));
        Assert.Null(response.RequestHeader("x-anonymous-username"));
    }

    [Theory(DisplayName = "Plugin: ldap-auth (access) caches LDAP Auth Credential")]
    [MemberData(nameof(Strategies))]
    public async Task Caches_credential(string strategy)
    {
        var response = await GetAsync(strategy, "ldap2.test", ("authorization", LdapProxyClient.Ldap("einstein:" + Password)));
        var key = LdapCacheKeys.For("127.0.0.1", fixture.Gateways.Server.Port, LdapTestServer.BaseDn, "cn", 2, "einstein", Password);

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.True(fixture.Gateways.Gateway(strategy).Cache.Contains(key));

        fixture.Gateways.Time.Advance(TimeSpan.FromSeconds(2 + 10));

        Assert.False(fixture.Gateways.Gateway(strategy).Cache.Contains(key));
    }

    private Task<LdapProxyResponse> GetAsync(string strategy, string host, params (string Name, string Value)[] headers) =>
        LdapProxyClient.GetAsync(fixture.Gateways.Gateway(strategy).Proxy, host, headers);

    private Task<LdapProxyResponse> PostAsync(string strategy, string host, string authorization) =>
        LdapProxyClient.SendAsync(fixture.Gateways.Gateway(strategy).Proxy, HttpMethod.Post, host, null, ("authorization", authorization));

    private Task<LdapProxyResponse> PostFormAsync(string strategy, string host, string authorization) =>
        LdapProxyClient.SendAsync(fixture.Gateways.Gateway(strategy).Proxy, HttpMethod.Post, host, new FormUrlEncodedContent([]), ("authorization", authorization));

    private static void AssertUnauthorized(LdapProxyResponse response, string challenge)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, response.Status);
        Assert.Equal(challenge, response.WwwAuthenticate);
    }
}
