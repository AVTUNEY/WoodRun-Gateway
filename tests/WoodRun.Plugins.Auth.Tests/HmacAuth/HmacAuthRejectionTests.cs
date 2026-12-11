using System.Net;
using WoodRun.Plugins.Auth.Tests.Support;

namespace WoodRun.Plugins.Auth.Tests.HmacAuth;

public sealed class HmacAuthRejectionTests(HmacAccessFixture fixture) : IClassFixture<HmacAccessFixture>
{
    private const string Host = "hmacauth.test";
    private const string Realm = "hmac realm=\"test-realm\"";
    private const string SignatureNotValid = "HMAC signature cannot be verified";
    private const string DateRequired = "HMAC signature cannot be verified, a valid date or x-date header is required for HMAC Authentication";
    private const string RequestLineSigned = "\nGET /request HTTP/1.1";

    private static readonly string _date = HmacSigner.Date;

    [Fact(DisplayName = "when realm is set should not be authorized when the hmac credentials are missing")]
    public async Task Rejects_missing_credentials_with_realm()
    {
        var response = await PostAsync(("date", _date));

        AssertUnauthorized(response, Realm, "Unauthorized");
    }

    [Fact(DisplayName = "when realm is not set should return a 401 with an invalid authorization header")]
    public async Task Rejects_invalid_authorization_without_realm()
    {
        var response = await HmacRequests.GetAsync(fixture.Gateway.Proxy, "hmacauth6.test", "/request",
            ("date", _date), ("proxy-authorization", "this is no hmac token at all is it?"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.Status);
        Assert.Equal("hmac", response.WwwAuthenticate);
    }

    [Fact(DisplayName = "should not be authorized when the HMAC signature is wrong")]
    public async Task Rejects_wrong_signature() =>
        AssertUnauthorized(await PostAsync(("date", _date), ("authorization", "asd")), Realm, SignatureNotValid);

    [Fact(DisplayName = "should not be authorized when the HMAC signature is not properly base64 encoded")]
    public async Task Rejects_signature_that_is_not_base64()
    {
        var authorization = "\"hmac username=\"bob\",algorithm=\"hmac-sha1\",headers=\"date\",signature=\"not really a base64 encoded value!!!\"";

        AssertUnauthorized(await PostAsync(("date", _date), ("authorization", authorization)), Realm, "HMAC signature does not match");
    }

    [Fact(DisplayName = "should not be authorized when date header is missing")]
    public async Task Rejects_missing_date() =>
        AssertUnauthorized(await PostAsync(("authorization", "asd")), Realm, DateRequired);

    [Fact(DisplayName = "should not be authorized with signature is wrong in proxy-authorization")]
    public async Task Rejects_wrong_proxy_authorization() =>
        AssertUnauthorized(await PostAsync(("date", _date), ("proxy-authorization", "asd")), Realm, SignatureNotValid);

    [Fact(DisplayName = "should not pass when passing only the digest")]
    public async Task Rejects_only_the_digest() =>
        AssertUnauthorized(await PostAsync(("date", _date), ("proxy-authorization", "hmac :dXNlcm5hbWU6cGFzc3dvcmQ=")), Realm, SignatureNotValid);

    [Theory(DisplayName = "should not pass when passing wrong hmac parameters")]
    [InlineData("proxy-authorization")]
    [InlineData("authorization")]
    public async Task Rejects_wrong_hmac_parameters(string header) =>
        AssertUnauthorized(await PostAsync(("date", _date), (header, "hmac username=,algorithm,headers,dXNlcm5hbWU6cGFzc3dvcmQ=")), Realm, SignatureNotValid);

    [Fact(DisplayName = "should not be authorized when passing only the username")]
    public async Task Rejects_only_the_username() =>
        AssertUnauthorized(await PostAsync(("date", _date), ("authorization", "hmac username")), Realm, SignatureNotValid);

    [Fact(DisplayName = "should not be authorized when authorization header is missing")]
    public async Task Rejects_missing_authorization() =>
        AssertUnauthorized(await PostAsync(("date", _date)), Realm, "Unauthorized");

    [Fact(DisplayName = "should not pass with username missing")]
    public async Task Rejects_missing_username()
    {
        var signature = HmacSigner.Sha1(HmacAccessConfig.Secret, "date: " + _date);
        var authorization = $"hmac algorithm=\"hmac-sha1\",headers=\"date\",signature=\"{signature}\"";

        var response = await GetAsync(("date", _date), ("authorization", authorization));

        AssertUnauthorized(response, Realm, SignatureNotValid);
    }

    [Fact(DisplayName = "should not pass with signature missing")]
    public async Task Rejects_missing_signature()
    {
        var response = await GetAsync(("date", _date), ("authorization", "hmac username=\"bob\",algorithm=\"hmac-sha1\",headers=\"date\""));

        AssertUnauthorized(response, Realm, SignatureNotValid);
    }

    [Theory(DisplayName = "should not pass with GET with a broken hmac authorization")]
    [InlineData("hmac username=\"bobb\",  algorithm=\"hmac-sha1\", headers=\"date content-md5 request-line\", signature=\"{0}\"")]
    [InlineData("hmac username=\"\",  algorithm=\"hmac-sha1\", headers=\"date content-md5 request-line\", signature=\"{0}\"")]
    [InlineData("hmac algorithm=\"hmac-sha1\", headers=\"date content-md5 request-line\", signature=\"{0}\"")]
    [InlineData("hmac username=\"bob\",  algorithm=\"hmac-sha1\",   wrong_header=\"date content-md5 request-line\", signature=\"{0}\"")]
    [InlineData("hmac username=\"bob\",  algorithm=\"hmac-sha1\",   headers=\"date content-md5 request-line\", wrong_signature=\"{0}\"")]
    [InlineData("hmac username=\"bob\",  algorithm=\"hmac-sha1\" headers=\"date content-md5 request-line\", signature=\"{0}\"")]
    public async Task Rejects_broken_authorization(string format)
    {
        var signature = HmacSigner.Sha1(HmacAccessConfig.Secret, "date: " + _date + "\ncontent-md5: md5" + RequestLineSigned);

        var response = await GetAsync(("date", _date), ("proxy-authorization", string.Format(System.Globalization.CultureInfo.InvariantCulture, format, signature)),
            ("authorization", "hello"), ("content-md5", "md5"));

        AssertUnauthorized(response, Realm, SignatureNotValid);
    }

    [Fact(DisplayName = "should not pass with GET with malformed hmac headers field")]
    public async Task Rejects_malformed_headers_field()
    {
        var signature = HmacSigner.Sha1(HmacAccessConfig.Secret, "date: " + _date + "\ncontent-md5: md5\nGET /request? HTTP/1.1");
        var authorization = $"hmac username=\"bob\",  algorithm=\"hmac-sha1\" headers=\"  date content-md5 request-line\",signature=\"{signature}\"";

        var response = await GetAsync(("date", _date), ("proxy-authorization", authorization), ("authorization", "hello"), ("content-md5", "md5"));

        AssertUnauthorized(response, Realm, SignatureNotValid);
    }

    [Fact(DisplayName = "should not pass with GET with wrong algorithm")]
    public async Task Rejects_wrong_algorithm()
    {
        var signature = HmacSigner.Sign(System.Security.Cryptography.HashAlgorithmName.SHA256, HmacAccessConfig.Secret, "date: " + _date + "\ncontent-md5: md5" + RequestLineSigned);
        var authorization = $"hmac username=\"bob\",algorithm=\"hmac-sha\",  headers=\"date content-md5 request-line\",signature=\"{signature}\"";

        var response = await GetAsync(("date", _date), ("proxy-authorization", authorization), ("authorization", "hello"), ("content-md5", "md5"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.Status);
        Assert.Equal(Realm, response.WwwAuthenticate);
    }

    [Fact(DisplayName = "should not pass with GET with both date and x-date missing")]
    public async Task Rejects_missing_date_and_x_date()
    {
        var signature = HmacSigner.Sha1(HmacAccessConfig.Secret, "content-md5: md5\nGET /request? HTTP/1.1");
        var authorization = $"hmac username=\"bob\",  algorithm=\"hmac-sha1\", headers=\"content-md5 request-line\",signature=\"{signature}\"";

        var response = await GetAsync(("proxy-authorization", authorization), ("authorization", "hello"), ("content-md5", "md5"));

        AssertUnauthorized(response, Realm, DateRequired);
    }

    [Fact(DisplayName = "should not pass with GET with x-date malformed")]
    public async Task Rejects_malformed_x_date()
    {
        var signature = HmacSigner.Sha1(HmacAccessConfig.Secret, "x-date: " + _date + "\ncontent-md5: md5\nGET /request? HTTP/1.1");
        var authorization = $"hmac username=\"bob\",algorithm=\"hmac-sha1\",  headers=\"x-date content-md5 request-line\",signature=\"{signature}\"";

        var response = await GetAsync(("x-date", "wrong date"), ("authorization", authorization), ("content-md5", "md5"));

        AssertUnauthorized(response, Realm, DateRequired);
    }

    private Task<HmacResponse> PostAsync(params (string Name, string Value)[] headers) =>
        HmacRequests.PostAsync(fixture.Gateway.Proxy, Host, "/", null, headers);

    private Task<HmacResponse> GetAsync(params (string Name, string Value)[] headers) =>
        HmacRequests.GetAsync(fixture.Gateway.Proxy, Host, "/request", headers);

    private static void AssertUnauthorized(HmacResponse response, string challenge, string message)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, response.Status);
        Assert.Equal(challenge, response.WwwAuthenticate);
        Assert.Equal(message, response.Message);
    }
}
