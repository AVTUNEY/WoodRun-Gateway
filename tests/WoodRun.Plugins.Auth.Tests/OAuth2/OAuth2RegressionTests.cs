using static WoodRun.Plugins.Auth.Tests.OAuth2.OAuth2AccessFixture;

namespace WoodRun.Plugins.Auth.Tests.OAuth2;

public sealed class OAuth2RegressionTests(OAuth2AccessFixture fixture) : IClassFixture<OAuth2AccessFixture>
{
    [Fact(DisplayName = "responds 401 when using global token against non-global plugin")]
    public async Task Global_token_against_local_plugin()
    {
        using var response = await OAuth2Gateway.SendAsync(fixture.Gateway.ProxySsl, HttpMethod.Post, "/anything", "oauth2_4.test", new() { ["access_token"] = GlobalToken });

        await OAuth2Assert.JsonAsync(response, 401, OAuth2Assert.Error("invalid_token", "The access token is global, but the current plugin is configured without 'global_credentials'"));
        Assert.Equal("Bearer error=\"invalid_token\", error_description=\"The access token is invalid or has expired\"", OAuth2Assert.Header(response, "WWW-Authenticate"));
    }
}
