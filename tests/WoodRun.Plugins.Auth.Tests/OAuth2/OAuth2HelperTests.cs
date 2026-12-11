using System.Text.Json.Nodes;
using WoodRun.Core.Tools;
using WoodRun.Plugins.Auth.OAuth2;

namespace WoodRun.Plugins.Auth.Tests.OAuth2;

public sealed class OAuth2HelperTests
{
    [Theory]
    [InlineData("2aC4cMSkAsMRtZbhHhiZkDW3sddRf_iTRGil1r9gi8w=", "2aC4cMSkAsMRtZbhHhiZkDW3sddRf_iTRGil1r9gi8w")]
    [InlineData("0LoS6Gtrw16r07+ZXsCf8MeAi21QHmKc3LJdUCA5w/o=", "0LoS6Gtrw16r07-ZXsCf8MeAi21QHmKc3LJdUCA5w_o")]
    [InlineData("1234", "1234")]
    [InlineData("abc123", "abc12w")]
    [InlineData("not base64!", "not base64!")]
    public void Normalizes_code_challenges_to_unpadded_base64url(string challenge, string expected)
    {
        var parameters = new OAuth2Parameters(new JsonObject { ["code_challenge"] = challenge });

        var (normalized, error, method) = OAuth2Pkce.RetrieveChallenge(parameters);

        Assert.Equal(expected, normalized);
        Assert.Null(error);
        Assert.Equal("S256", method);
    }

    [Fact]
    public void Accepts_a_lowercase_challenge_method()
    {
        var parameters = new OAuth2Parameters(new JsonObject { ["code_challenge"] = "1234", ["code_challenge_method"] = "s256" });

        Assert.Null(OAuth2Pkce.RetrieveChallenge(parameters).Error);
    }

    [Fact]
    public void Encodes_redirect_parameters_sorted_with_lowercase_escapes()
    {
        var parsed = SocketUrl.Parse("http://google.test/callback?foo=bar&code=123")!;
        var response = new JsonObject { ["code"] = "abc", ["error_description"] = "a, b/c", ["state"] = "x y" };

        Assert.Equal("http://google.test/callback?code=abc&error_description=a%2c%20b%2fc&foo=bar&state=x%20y", OAuth2RedirectUri.Build(parsed, response, inFragment: false));
    }

    [Fact]
    public void Implicit_grants_answer_in_the_fragment()
    {
        var parsed = SocketUrl.Parse("http://google.test/callback")!;
        var response = new JsonObject { ["access_token"] = "t", ["token_type"] = "bearer", ["expires_in"] = 5, ["state"] = "wot" };

        Assert.Equal("http://google.test/callback#access_token=t&expires_in=5&state=wot&token_type=bearer", OAuth2RedirectUri.Build(parsed, response, inFragment: true));
    }

    [Theory]
    [InlineData("Ym9i", "bob")]
    [InlineData("Ym9i==garbage", "bob")]
    [InlineData("Ym9iOmRlbW8", "bob:demo")]
    public void Decodes_base64_like_nginx(string encoded, string expected) =>
        Assert.Equal(expected, System.Text.Encoding.UTF8.GetString(OAuth2Base64.Decode(encoded)!));

    [Theory]
    [InlineData("a")]
    [InlineData("Ym9i!")]
    [InlineData("Ym9-")]
    public void Rejects_invalid_base64(string encoded) => Assert.Null(OAuth2Base64.Decode(encoded));

    [Fact]
    public void Treats_json_null_and_false_like_lua()
    {
        var parameters = new OAuth2Parameters(new JsonObject { ["a"] = null, ["b"] = false, ["c"] = "  ", ["d"] = 12 });

        Assert.True(parameters.IsTruthy("a"));
        Assert.False(parameters.IsTruthy("b"));
        Assert.False(parameters.IsTruthy("missing"));
        Assert.False(parameters.IsBlank("a"));
        Assert.True(parameters.IsBlank("b"));
        Assert.True(parameters.IsBlank("c"));
        Assert.False(parameters.IsBlank("d"));
        Assert.Equal("12", parameters.Coerced("d"));
    }
}
