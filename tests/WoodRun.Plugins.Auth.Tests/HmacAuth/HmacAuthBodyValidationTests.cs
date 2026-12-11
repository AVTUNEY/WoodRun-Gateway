using System.Net;
using WoodRun.Plugins.Auth.Tests.Support;

namespace WoodRun.Plugins.Auth.Tests.HmacAuth;

public sealed class HmacAuthBodyValidationTests(HmacAccessFixture fixture) : IClassFixture<HmacAccessFixture>
{
    private const string Host = "hmacauth4.test";
    private const string Path = "/request";
    private const string PostBody = """{"a":"apple","b":"ball"}""";
    private const string SignatureNotSame = "HMAC signature does not match";

    private static readonly string _date = HmacSigner.Date;
    private static readonly string _digest = HmacSigner.Digest(PostBody);

    [Fact(DisplayName = "should return 401 when body validation enabled and no digest header is present")]
    public async Task Rejects_body_without_digest()
    {
        var response = await PostAsync(PostBody, ("date", _date), ("authorization", DateAuthorization()));

        AssertDoesNotMatch(response);
    }

    [Fact(DisplayName = "should return 200 when body validation enabled and no body and no digest header is present")]
    public async Task Passes_without_body_and_digest() =>
        Assert.Equal(HttpStatusCode.OK, (await GetAsync(("date", _date), ("authorization", DateAuthorization()))).Status);

    [Fact(DisplayName = "should return 200 when body validation enabled and no body and an digest header is present")]
    public async Task Passes_without_body_with_digest()
    {
        var digest = HmacSigner.Digest("");

        var response = await GetAsync(("date", _date), ("digest", digest), ("authorization", DigestAuthorization(digest)));

        Assert.Equal(HttpStatusCode.OK, response.Status);
    }

    [Fact(DisplayName = "should pass with GET when body validation enabled")]
    public async Task Passes_get_with_body_validation() =>
        Assert.Equal(HttpStatusCode.OK, (await GetAsync(("date", _date), ("authorization", DateAuthorization()))).Status);

    [Fact(DisplayName = "should pass with POST when body validation enabled and digest header present")]
    public async Task Passes_post_with_digest() =>
        Assert.Equal(HttpStatusCode.OK, (await PostAsync(PostBody, ("date", _date), ("digest", _digest), ("authorization", DigestAuthorization(_digest)))).Status);

    [Fact(DisplayName = "should pass with POST when body validation enabled but digest header not used")]
    public async Task Passes_post_with_digest_header() =>
        Assert.Equal(HttpStatusCode.OK, (await PostAsync(PostBody, ("date", _date), ("digest", _digest), ("authorization", DigestAuthorization(_digest)))).Status);

    [Fact(DisplayName = "should not pass with POST when body validation enabled and digest header missing")]
    public async Task Rejects_post_without_digest_header() =>
        AssertDoesNotMatch(await PostAsync(PostBody, ("date", _date), ("authorization", DigestAuthorization(_digest))));

    [Fact(DisplayName = "should not pass with POST when body validation enabled and postBody is tampered")]
    public async Task Rejects_tampered_body() =>
        AssertDoesNotMatch(await PostAsync("abc", ("date", _date), ("digest", _digest), ("authorization", DigestAuthorization(_digest))));

    [Fact(DisplayName = "should not pass with POST when body validation enabled and digest header is tampered")]
    public async Task Rejects_tampered_digest() =>
        AssertDoesNotMatch(await PostAsync(PostBody, ("date", _date), ("digest", _digest + "spoofed"), ("authorization", DigestAuthorization(_digest))));

    private static string DateAuthorization()
    {
        var signature = HmacSigner.Sha1(HmacAccessConfig.Secret, "date: " + _date);
        return $"\"hmac username=\"bob\",algorithm=\"hmac-sha1\",headers=\"date\",signature=\"{signature}\"";
    }

    private static string DigestAuthorization(string digest)
    {
        var signature = HmacSigner.Sha1(HmacAccessConfig.Secret, "date: " + _date + "\ndigest: " + digest);
        return $"\"hmac username=\"bob\",algorithm=\"hmac-sha1\",headers=\"date digest\",signature=\"{signature}\"";
    }

    private static void AssertDoesNotMatch(HmacResponse response)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, response.Status);
        Assert.Equal("hmac", response.WwwAuthenticate);
        Assert.Equal(SignatureNotSame, response.Message);
    }

    private Task<HmacResponse> GetAsync(params (string Name, string Value)[] headers) =>
        HmacRequests.GetAsync(fixture.Gateway.Proxy, Host, Path, headers);

    private Task<HmacResponse> PostAsync(string body, params (string Name, string Value)[] headers) =>
        HmacRequests.PostAsync(fixture.Gateway.Proxy, Host, Path, body, headers);
}
