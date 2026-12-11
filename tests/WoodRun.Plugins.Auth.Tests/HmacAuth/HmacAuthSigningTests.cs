using System.Net;
using System.Security.Cryptography;
using WoodRun.Plugins.Auth.Tests.Support;

namespace WoodRun.Plugins.Auth.Tests.HmacAuth;

public sealed class HmacAuthSigningTests(HmacAccessFixture fixture) : IClassFixture<HmacAccessFixture>
{
    private const string Host = "hmacauth.test";
    private const string Path = "/request";
    private const string Md5Line = "\ncontent-md5: md5";
    private const string RequestLine = "\nGET /request HTTP/1.1";

    private static readonly string _date = HmacSigner.Date;
    private static readonly string _dateOnly = DateOnlyAuthorization();

    [Fact(DisplayName = "should pass with GET")]
    public async Task Passes_with_get()
    {
        var response = await GetAsync(("date", _date), ("authorization", _dateOnly));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal(_dateOnly, response.UpstreamHeader("authorization"));
    }

    [Fact(DisplayName = "should pass with GET and proxy-authorization")]
    public async Task Passes_with_proxy_authorization() =>
        Assert.Equal(HttpStatusCode.OK, (await GetAsync(("date", _date), ("proxy-authorization", _dateOnly))).Status);

    [Fact(DisplayName = "should pass with POST")]
    public async Task Passes_with_post()
    {
        var response = await PostAsync(("date", _date), ("authorization", _dateOnly));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal(_dateOnly, response.UpstreamHeader("authorization"));
    }

    [Fact(DisplayName = "should pass with GET and valid authorization and wrong proxy-authorization")]
    public async Task Passes_with_valid_authorization_and_wrong_proxy_authorization()
    {
        var response = await PostAsync(("date", _date), ("proxy-authorization", "hmac username"), ("authorization", _dateOnly));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal(_dateOnly, response.UpstreamHeader("authorization"));
    }

    [Fact(DisplayName = "should pass with GET and invalid authorization and valid proxy-authorization")]
    public async Task Passes_with_invalid_authorization_and_valid_proxy_authorization() =>
        Assert.Equal(HttpStatusCode.OK, (await PostAsync(("date", _date), ("proxy-authorization", _dateOnly), ("authorization", "hello"))).Status);

    [Fact(DisplayName = "should pass with GET with content-md5 header")]
    public async Task Passes_with_content_md5()
    {
        var signature = Sha1("date: " + _date + Md5Line);
        var authorization = $"hmac username=\"bob\",algorithm=\"hmac-sha1\",headers=\"date content-md5\",signature=\"{signature}\"";

        Assert.Equal(HttpStatusCode.OK, (await GetWithMd5Async(authorization)).Status);
    }

    [Fact(DisplayName = "should pass with GET with request-line")]
    public async Task Passes_with_request_line() =>
        Assert.Equal(HttpStatusCode.OK, (await GetWithMd5Async(Spaced("date content-md5 request-line", Sha1("date: " + _date + Md5Line + RequestLine)))).Status);

    [Fact(DisplayName = "should pass with GET with @request-target")]
    public async Task Passes_with_request_target()
    {
        var signature = Sha1("date: " + _date + Md5Line + "\n@request-target: get /request");

        Assert.Equal(HttpStatusCode.OK, (await GetWithMd5Async(Spaced("date content-md5 @request-target", signature))).Status);
    }

    [Fact(DisplayName = "should encode http-1 requests as http/1.0")]
    public async Task Encodes_http_1_0_requests()
    {
        var authorization = Spaced("date content-md5 request-line", Sha1("date: " + _date + Md5Line + "\nGET /request HTTP/1.0"));

        var response = await HmacRequests.SendAsync(fixture.Gateway.Proxy, HttpMethod.Get, Host, Path, null,
            [("date", _date), ("proxy-authorization", authorization), ("authorization", "hello"), ("content-md5", "md5")], HttpVersion.Version10);

        Assert.Equal(HttpStatusCode.OK, response.Status);
    }

    [Fact(DisplayName = "should pass with GET with no space or space between hmac signatures fields")]
    public async Task Passes_with_or_without_spaces_between_fields()
    {
        var signature = Sha1("date: " + _date + Md5Line + RequestLine);
        var authorization = $"hmac username=\"bob\",algorithm=\"hmac-sha1\",  headers=\"date content-md5 request-line\",signature=\"{signature}\"";

        Assert.Equal(HttpStatusCode.OK, (await GetWithMd5Async(authorization)).Status);
    }

    [Fact(DisplayName = "should pass the right headers to the upstream server")]
    public async Task Passes_consumer_headers_upstream()
    {
        var signature = HmacSigner.Sign(HashAlgorithmName.SHA256, HmacAccessConfig.Secret, "date: " + _date + Md5Line + RequestLine);
        var authorization = $"hmac username=\"bob\",algorithm=\"hmac-sha256\",  headers=\"date content-md5 request-line\",signature=\"{signature}\"";

        var response = await GetWithMd5Async(authorization);

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal(HmacAccessConfig.ConsumerId, response.UpstreamHeader("x-consumer-id"));
        Assert.Equal("bob", response.UpstreamHeader("x-consumer-username"));
        Assert.Equal("bob", response.UpstreamHeader("x-credential-identifier"));
        Assert.Null(response.UpstreamHeader("x-anonymous-consumer"));
    }

    [Fact(DisplayName = "should pass with GET with x-date header")]
    public async Task Passes_with_x_date()
    {
        var signature = Sha1("x-date: " + _date + Md5Line + RequestLine);
        var authorization = $"hmac username=\"bob\",algorithm=\"hmac-sha1\",  headers=\"x-date content-md5 request-line\",signature=\"{signature}\"";

        Assert.Equal(HttpStatusCode.OK, (await GetAsync(("x-date", _date), ("authorization", authorization), ("content-md5", "md5"))).Status);
    }

    [Fact(DisplayName = "should pass with GET with x-date malformed but date correct")]
    public async Task Passes_with_malformed_x_date_and_correct_date()
    {
        var signature = Sha1("content-md5: md5" + RequestLine);
        var authorization = $"hmac username=\"bob\",algorithm=\"hmac-sha1\",  headers=\"content-md5 request-line\",signature=\"{signature}\"";

        Assert.Equal(HttpStatusCode.OK, (await GetAsync(("x-date", "wrong date"), ("date", _date), ("authorization", authorization), ("content-md5", "md5"))).Status);
    }

    [Fact(DisplayName = "should pass with x-date malformed but date correct and used for signature")]
    public async Task Passes_with_malformed_x_date_and_signed_date()
    {
        var signature = Sha1("date: " + _date + Md5Line + RequestLine);
        var authorization = $"hmac username=\"bob\",algorithm=\"hmac-sha1\",  headers=\"date content-md5 request-line\",signature=\"{signature}\"";

        Assert.Equal(HttpStatusCode.OK, (await GetAsync(("x-date", "wrong date"), ("date", _date), ("authorization", authorization), ("content-md5", "md5"))).Status);
    }

    [Fact(DisplayName = "should with x-date malformed and used for signature but skew test pass")]
    public async Task Passes_with_signed_malformed_x_date()
    {
        var signature = Sha1("x-date: wrong date" + Md5Line + RequestLine);
        var authorization = $"hmac username=\"bob\",algorithm=\"hmac-sha1\",  headers=\"x-date content-md5 request-line\",signature=\"{signature}\"";

        Assert.Equal(HttpStatusCode.OK, (await GetAsync(("x-date", "wrong date"), ("date", _date), ("authorization", authorization), ("content-md5", "md5"))).Status);
    }

    [Fact(DisplayName = "should pass with date malformed and used for signature but skew test pass")]
    public async Task Passes_with_signed_malformed_date()
    {
        var signature = Sha1("date: wrong date" + Md5Line + RequestLine);
        var authorization = $"hmac username=\"bob\",algorithm=\"hmac-sha1\",  headers=\"date content-md5 request-line\",signature=\"{signature}\"";

        Assert.Equal(HttpStatusCode.OK, (await GetAsync(("x-date", _date), ("date", "wrong date"), ("authorization", authorization), ("content-md5", "md5"))).Status);
    }

    private static string Sha1(string signingString) => HmacSigner.Sha1(HmacAccessConfig.Secret, signingString);

    private static string Spaced(string headers, string signature) =>
        $"hmac username=\"bob\",  algorithm=\"hmac-sha1\", headers=\"{headers}\", signature=\"{signature}\"";

    private static string DateOnlyAuthorization() =>
        $"hmac username=\"bob\",algorithm=\"hmac-sha1\",headers=\"date\",signature=\"{Sha1("date: " + _date)}\"";

    private Task<HmacResponse> GetWithMd5Async(string authorization) =>
        GetAsync(("date", _date), ("proxy-authorization", authorization), ("authorization", "hello"), ("content-md5", "md5"));

    private Task<HmacResponse> GetAsync(params (string Name, string Value)[] headers) =>
        HmacRequests.GetAsync(fixture.Gateway.Proxy, Host, Path, headers);

    private Task<HmacResponse> PostAsync(params (string Name, string Value)[] headers) =>
        HmacRequests.PostAsync(fixture.Gateway.Proxy, Host, Path, null, headers);
}
