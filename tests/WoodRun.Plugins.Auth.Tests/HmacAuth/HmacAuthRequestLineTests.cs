using System.Net;
using System.Security.Cryptography;
using WoodRun.Plugins.Auth.Tests.Support;

namespace WoodRun.Plugins.Auth.Tests.HmacAuth;

public sealed class HmacAuthRequestLineTests(HmacAccessFixture fixture) : IClassFixture<HmacAccessFixture>
{
    private const string EnforcingHost = "hmacauth5.test";
    private const string LimitedHost = "hmacauth6.test";
    private const string SignedHeaders = "date content-md5 request-line";

    private static readonly string _date = HmacSigner.Date;

    [Fact(DisplayName = "should pass with GET with request-line")]
    public async Task Passes_with_request_line() =>
        Assert.Equal(HttpStatusCode.OK, (await SignedGetAsync(EnforcingHost, "/request", "/request")).Status);

    [Fact(DisplayName = "should fail with GET with request-line having query param but signed without query param")]
    public async Task Fails_when_query_is_not_signed()
    {
        var first = await SignedGetAsync(EnforcingHost, "/request?name=foo", "/request");
        var second = await SignedGetAsync(EnforcingHost, "/request/?name=foo", "/request/");

        Assert.Equal(HttpStatusCode.Unauthorized, first.Status);
        Assert.Equal("hmac", first.WwwAuthenticate);
        Assert.Equal(HttpStatusCode.Unauthorized, second.Status);
        Assert.Equal("hmac", second.WwwAuthenticate);
    }

    [Fact(DisplayName = "should pass with GET with request-line having query param")]
    public async Task Passes_with_signed_query()
    {
        Assert.Equal(HttpStatusCode.OK, (await SignedGetAsync(EnforcingHost, "/request?name=foo", "/request?name=foo")).Status);
        Assert.Equal(HttpStatusCode.OK, (await SignedGetAsync(EnforcingHost, "/request/?name=foo", "/request/?name=foo")).Status);
    }

    [Fact(DisplayName = "should pass with GET with request-line having encoded query param")]
    public async Task Passes_with_encoded_query()
    {
        var plain = "/request?name=" + Uri.EscapeDataString("foo bar");
        var accented = "/request?name=" + Uri.EscapeDataString("foo bár");

        var first = await SignedGetAsync(EnforcingHost, plain, plain);
        var second = await SignedGetAsync(EnforcingHost, accented, accented);

        Assert.Equal(HttpStatusCode.OK, first.Status);
        Assert.Equal("foo bar", first.Json!["uri_args"]!["name"]!.GetValue<string>());
        Assert.Equal(HttpStatusCode.OK, second.Status);
        Assert.Equal("foo bár", second.Json!["uri_args"]!["name"]!.GetValue<string>());
    }

    [Fact(DisplayName = "should pass with GET with request-line having multiple query params")]
    public async Task Passes_with_multiple_query_params()
    {
        var uri = "/request?name=" + Uri.EscapeDataString("foo bar") + "&address=" + Uri.EscapeDataString("san francisco");

        var response = await SignedGetAsync(EnforcingHost, uri, uri);

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal("foo bar", response.Json!["uri_args"]!["name"]!.GetValue<string>());
        Assert.Equal("san francisco", response.Json!["uri_args"]!["address"]!.GetValue<string>());
    }

    [Fact(DisplayName = "should pass with GET with request-line having multiple same query param")]
    public async Task Passes_with_repeated_query_param()
    {
        var response = await SignedGetAsync(EnforcingHost, "/request?name=foo&name=bar", "/request?name=foo&name=bar");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal("foo", response.Json!["uri_args"]!["name"]![0]!.GetValue<string>());
        Assert.Equal("bar", response.Json!["uri_args"]!["name"]![1]!.GetValue<string>());
    }

    [Fact(DisplayName = "should pass with GET with request-line having no uri")]
    public async Task Passes_without_uri() =>
        Assert.Equal(HttpStatusCode.OK, (await SignedGetAsync(EnforcingHost, "/", "/")).Status);

    [Fact(DisplayName = "should pass with GET with request-line having encoded path param")]
    public async Task Passes_with_encoded_path()
    {
        var uri = "/request/" + Uri.EscapeDataString("some value") + "/?name=foo&name=bar";

        var response = await SignedGetAsync(EnforcingHost, uri, uri);

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal("foo", response.Json!["uri_args"]!["name"]![0]!.GetValue<string>());
        Assert.Equal("bar", response.Json!["uri_args"]!["name"]![1]!.GetValue<string>());
        Assert.Equal("/request/some value/", response.Json!["vars"]!["uri"]!.GetValue<string>());
    }

    [Fact(DisplayName = "should fail with GET when enforced header request-line missing")]
    public async Task Fails_without_enforced_request_line()
    {
        var signature = HmacSigner.Sha1(HmacAccessConfig.Secret, "date: " + _date + "\ncontent-md5: md5");

        var response = await GetAsync(EnforcingHost, "/request", Authorization("hmac-sha1", "date content-md5", signature));

        Assert.Equal(HttpStatusCode.Unauthorized, response.Status);
        Assert.Equal("hmac", response.WwwAuthenticate);
    }

    [Theory(DisplayName = "should pass with GET with a stronger digest")]
    [InlineData("hmac-sha384")]
    [InlineData("hmac-sha512")]
    public async Task Passes_with_stronger_digests(string algorithm) =>
        Assert.Equal(HttpStatusCode.OK, (await SignedGetAsync(EnforcingHost, "/request", "/request", algorithm)).Status);

    [Fact(DisplayName = "should not pass with hmac-sha512")]
    public async Task Rejects_algorithm_outside_the_configured_list()
    {
        var response = await SignedGetAsync(LimitedHost, "/request", "/request", "hmac-sha512");

        Assert.Equal(HttpStatusCode.Unauthorized, response.Status);
        Assert.Equal("hmac", response.WwwAuthenticate);
    }

    [Fact(DisplayName = "should return a 401 with an invalid authorization header")]
    public async Task Rejects_invalid_proxy_authorization()
    {
        var response = await GetAsync(LimitedHost, "/request", "this is no hmac token at all is it?");

        Assert.Equal(HttpStatusCode.Unauthorized, response.Status);
        Assert.Equal("hmac", response.WwwAuthenticate);
    }

    [Fact(DisplayName = "should pass with hmac-sha1")]
    public async Task Passes_with_sha1_on_the_limited_route() =>
        Assert.Equal(HttpStatusCode.OK, (await SignedGetAsync(LimitedHost, "/request", "/request")).Status);

    private Task<HmacResponse> SignedGetAsync(string host, string uri, string signedUri, string algorithm = "hmac-sha1")
    {
        var signingString = "date: " + _date + "\ncontent-md5: md5\nGET " + signedUri + " HTTP/1.1";
        var signature = HmacSigner.Sign(Digest(algorithm), HmacAccessConfig.Secret, signingString);
        return GetAsync(host, uri, Authorization(algorithm, SignedHeaders, signature));
    }

    private Task<HmacResponse> GetAsync(string host, string uri, string authorization) =>
        HmacRequests.GetAsync(fixture.Gateway.Proxy, host, uri, ("date", _date), ("proxy-authorization", authorization), ("content-md5", "md5"));

    private static string Authorization(string algorithm, string headers, string signature) =>
        $"hmac username=\"bob\",  algorithm=\"{algorithm}\", headers=\"{headers}\", signature=\"{signature}\"";

    private static HashAlgorithmName Digest(string algorithm) => algorithm switch
    {
        "hmac-sha384" => HashAlgorithmName.SHA384,
        "hmac-sha512" => HashAlgorithmName.SHA512,
        "hmac-sha256" => HashAlgorithmName.SHA256,
        _ => HashAlgorithmName.SHA1,
    };
}
