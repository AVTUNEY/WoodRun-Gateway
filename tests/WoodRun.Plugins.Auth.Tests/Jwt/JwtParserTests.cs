using System.Security.Cryptography;
using System.Text;
using WoodRun.Plugins.Auth.Jwt;

namespace WoodRun.Plugins.Auth.Tests.Jwt;

public sealed class JwtParserTests
{
    [Theory(DisplayName = "Ed25519 verifies the RFC 8032 test vectors")]
    [InlineData("d75a980182b10ab7d54bfed3c964073a0ee172f3daa62325af021a68f707511a", "", "e5564300c360ac729086e2cc806e828a84877f1eb8e5d974d873e065224901555fb8821590a33bacc61e39701cf9b46bd25bf5f0595bbe24655141438e7a100b")]
    [InlineData("3d4017c3e843895a92b70aa74d1b7ebc9c982ccf2ec4968cc0cd55f12af4660c", "72", "92a009a9f0d4cab8720e820b5f642540a2b27b5416503f8fb3762223ebdb69da085ac1e43e15996e458f3613d0f11d8c387b2eaeb4302aeeb00d291612bb0c00")]
    public void Verifies_rfc_vectors(string publicKey, string message, string signature)
    {
        var key = Convert.FromHexString(publicKey);
        var data = Convert.FromHexString(message);
        var sig = Convert.FromHexString(signature);

        Assert.True(Ed25519.Verify(key, data, sig));
        sig[0] ^= 1;
        Assert.False(Ed25519.Verify(key, data, sig));
    }

    [Fact(DisplayName = "Plugin: jwt (parser) refuses invalid alg")]
    public void Refuses_unknown_algorithms()
    {
        var token = Segment("""{"typ":"JWT","alg":"foo"}""") + "." + Segment("""{"iss":"x"}""") + ".c2ln";

        Assert.Equal("invalid alg", JwtToken.Decode(token).Error);
    }

    [Theory(DisplayName = "Plugin: jwt (parser) accepts a valid encoding request")]
    [InlineData("""{"typ":"JWT","alg":"HS256"}""")]
    [InlineData("""{"typ":"jwt","alg":"HS256"}""")]
    [InlineData("""{"alg":"HS256"}""")]
    public void Decodes_headers_with_any_typ(string header)
    {
        var token = Segment(header) + "." + Segment("""{"iss":"x"}""") + "." + Convert.ToBase64String(HMACSHA256.HashData("k"u8, "x"u8));

        Assert.NotNull(JwtToken.Decode(token.TrimEnd('=').Replace('+', '-').Replace('/', '_')).Token);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("abc.def")]
    [InlineData("!!.!!.!!")]
    public void Reports_bad_json(string token) =>
        Assert.Equal("invalid JSON", JwtToken.Decode(token).Error);

    [Theory]
    [InlineData("YWJj", "abc")]
    [InlineData("YWJj==ignored", "abc")]
    [InlineData("_-8", "ÿï")]
    public void Decodes_base64url_like_nginx(string input, string expected) =>
        Assert.Equal(Encoding.Latin1.GetBytes(expected), Base64Url.Decode(input));

    [Theory]
    [InlineData("a")]
    [InlineData("ab+c")]
    public void Rejects_invalid_base64url(string input) => Assert.Null(Base64Url.Decode(input));

    private static string Segment(string json) => Convert.ToBase64String(Encoding.UTF8.GetBytes(json)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
