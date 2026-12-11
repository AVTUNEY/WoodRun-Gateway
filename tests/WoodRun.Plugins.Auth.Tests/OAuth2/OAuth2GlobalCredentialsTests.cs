using static WoodRun.Plugins.Auth.Tests.OAuth2.OAuth2AccessFixture;

namespace WoodRun.Plugins.Auth.Tests.OAuth2;

public sealed class OAuth2GlobalCredentialsTests(OAuth2AccessFixture fixture) : IClassFixture<OAuth2AccessFixture>
{
    private const string InvalidTokenChallenge = "Bearer error=\"invalid_token\", error_description=\"The access token is invalid or has expired\"";

    [Fact(DisplayName = "does not access two different APIs that are not sharing global credentials")]
    public async Task Global_token_on_a_local_plugin()
    {
        using var global = await GetAsync("oauth2_8.test", GlobalToken);
        using var local = await GetAsync("oauth2.test", GlobalToken);

        Assert.Equal(200, (int)global.StatusCode);
        Assert.Equal(401, (int)local.StatusCode);
        Assert.Equal(InvalidTokenChallenge, OAuth2Assert.Header(local, "WWW-Authenticate"));
    }

    [Fact(DisplayName = "does not access two different APIs that are not sharing global credentials 2")]
    public async Task Local_token_on_a_global_plugin()
    {
        using var global = await GetAsync("oauth2_8.test", Token1);
        using var local = await GetAsync("oauth2.test", Token1);

        Assert.Equal(401, (int)global.StatusCode);
        Assert.Equal(InvalidTokenChallenge, OAuth2Assert.Header(global, "WWW-Authenticate"));
        Assert.Equal(200, (int)local.StatusCode);
    }

    [Fact(DisplayName = "access two different APIs that are sharing global credentials")]
    public async Task Global_token_on_two_global_plugins()
    {
        using var first = await GetAsync("oauth2_8.test", GlobalToken);
        using var second = await GetAsync("oauth2_9.test", GlobalToken);

        Assert.Equal(200, (int)first.StatusCode);
        Assert.Equal(200, (int)second.StatusCode);
    }

    private Task<HttpResponseMessage> GetAsync(string host, string token) =>
        OAuth2Gateway.SendAsync(fixture.Gateway.ProxySsl, HttpMethod.Get, "/request", host, headers: [("Authorization", "bearer " + token)]);
}
