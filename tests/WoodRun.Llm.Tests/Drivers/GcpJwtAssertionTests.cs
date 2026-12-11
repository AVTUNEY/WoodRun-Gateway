using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using WoodRun.Llm.Drivers.Gemini;
using WoodRun.Llm.Tests.Support;

namespace WoodRun.Llm.Tests.Drivers;

public sealed class GcpJwtAssertionTests
{
    private static readonly DateTimeOffset _now = new(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact(DisplayName = "gcp: the JWT bearer assertion is RS256-signed with the service account key")]
    public void Signs_the_assertion()
    {
        var account = GcpServiceAccount.Parse(GeminiServiceAccounts.Json("https://oauth2.example.test/token")).Value!;

        var parts = GcpJwtAssertion.Create(account, _now).Split('.');

        Assert.Equal(3, parts.Length);
        JsonAssert.Same("""{"alg":"RS256","typ":"JWT"}""", Decode(parts[0]));
        var expiry = _now.ToUnixTimeSeconds() + 3600;
        JsonAssert.Same(
            $$"""{"iss":"woodrun@project.iam.gserviceaccount.com","scope":"https://www.googleapis.com/auth/cloud-platform","aud":"https://oauth2.example.test/token","iat":{{_now.ToUnixTimeSeconds()}},"exp":{{expiry}}}""",
            Decode(parts[1]));
        var signed = Encoding.ASCII.GetBytes(parts[0] + "." + parts[1]);
        Assert.True(GeminiServiceAccounts.Key.VerifyData(signed, Base64Url.DecodeFromChars(parts[2]), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));
    }

    [Fact(DisplayName = "gcp: the token endpoint defaults to Google OAuth2")]
    public void Defaults_the_token_endpoint()
    {
        var json = JsonNode.Parse(GeminiServiceAccounts.Json("x"))!.AsObject();
        json.Remove("token_uri");

        Assert.Equal(GcpServiceAccount.DefaultTokenUri, GcpServiceAccount.Parse(json.ToJsonString()).Value!.TokenUri);
    }

    [Theory(DisplayName = "gcp: broken service account JSON is rejected")]
    [InlineData("not json")]
    [InlineData("""{"client_email":"a@b"}""")]
    [InlineData("""{"client_email":"a@b","private_key":"-----BEGIN PRIVATE KEY-----\nAAAA\n-----END PRIVATE KEY-----\n"}""")]
    public void Rejects_broken_accounts(string json) => Assert.False(GcpServiceAccount.Parse(json).IsSuccess);

    [Fact(DisplayName = "gcp: access tokens are minted once and cached until one minute before expiry")]
    public async Task Caches_access_tokens()
    {
        await using var endpoint = await GeminiTokenEndpoint.StartAsync(expiresIn: 3600);
        var time = new CloudManualTime(_now);
        var identity = new GeminiIdentity(GcpServiceAccount.Parse(GeminiServiceAccounts.Json(endpoint.Url)).Value!, TestDrivers.Services.Http, time);

        var first = await identity.TokenAsync(TestContext.Current.CancellationToken);
        time.Now = _now.AddSeconds(3539);
        var cached = await identity.TokenAsync(TestContext.Current.CancellationToken);
        time.Now = _now.AddSeconds(3541);
        var refreshed = await identity.TokenAsync(TestContext.Current.CancellationToken);

        Assert.Equal(("token-1", "token-1", "token-2"), (first.Value, cached.Value, refreshed.Value));
        Assert.Equal(2, endpoint.Forms.Count);
        Assert.StartsWith("grant_type=urn%3Aietf%3Aparams%3Aoauth%3Agrant-type%3Ajwt-bearer&assertion=", endpoint.Forms.First(), StringComparison.Ordinal);
    }

    [Fact(DisplayName = "gcp: a failing token endpoint is reported")]
    public async Task Reports_token_failures()
    {
        var account = GcpServiceAccount.Parse(GeminiServiceAccounts.Json("http://127.0.0.1:1/token")).Value!;

        var token = await new GeminiIdentity(account, TestDrivers.Services.Http, TimeProvider.System).TokenAsync(TestContext.Current.CancellationToken);

        Assert.StartsWith("GCP access token request failed: ", token.Error, StringComparison.Ordinal);
    }

    private static string Decode(string part) => Encoding.UTF8.GetString(Base64Url.DecodeFromChars(part));
}
