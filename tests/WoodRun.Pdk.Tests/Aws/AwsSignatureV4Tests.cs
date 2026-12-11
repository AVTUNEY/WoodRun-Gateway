using WoodRun.Pdk.Aws;

namespace WoodRun.Pdk.Tests.Aws;

public sealed class AwsSignatureV4Tests
{
    private const string AccessKey = "AKIDEXAMPLE";
    private const string Secret = "wJalrXUtnFEMI/K7MDENG+bPxRfiCYEXAMPLEKEY";

    private static readonly DateTimeOffset _timestamp = new(2015, 8, 30, 12, 36, 0, TimeSpan.Zero);

    [Theory(DisplayName = "AWS SigV4 test suite vectors")]
    [InlineData("GET", "/", "", "5fa00fa31553b73ebf1942676e86291e8372ff2a2260956d9b8aae1d763fbf31")]
    [InlineData("GET", "/", "Param2=value2&Param1=value1", "b97d918cfa904a5beff61c982a1b6f458b799221646efd99d3219ec94cdf2500")]
    [InlineData("POST", "/", "", "5da7c1a2acd57cee7505fc6676e4e544621c30862966e37dddb68e92efbe5d6b")]
    [InlineData("POST", "/", "Param1=value1", "28038455d6de14eafc1f9222cf5aa6f1a96197d7deb8263271d420d138af7f11")]
    [InlineData("GET", "/example space/", "", "652487583200325589f1fba4c7e578f72c47cb61beeca81406b39ddec1366741")]
    public void Signs_test_suite_vectors(string method, string path, string query, string signature)
    {
        var request = new AwsSigningRequest(method, path, AwsUriEncoding.ParseQuery(query), [new("Host", "example.amazonaws.com")], null, "us-east-1", "service");

        var signed = AwsSignatureV4.Sign(request, Credentials(), _timestamp);

        Assert.Equal($"AWS4-HMAC-SHA256 Credential=AKIDEXAMPLE/20150830/us-east-1/service/aws4_request, SignedHeaders=host;x-amz-date, Signature={signature}", signed.Authorization);
        Assert.Contains(new KeyValuePair<string, string>("X-Amz-Date", "20150830T123600Z"), signed.Headers);
    }

    [Fact(DisplayName = "AWS SigV4 documentation example: IAM ListUsers")]
    public void Signs_iam_list_users_example()
    {
        var request = new AwsSigningRequest(
            "GET",
            "/",
            [new("Action", "ListUsers"), new("Version", "2010-05-08")],
            [new("Host", "iam.amazonaws.com"), new("content-type", "application/x-www-form-urlencoded; charset=utf-8")],
            null,
            "us-east-1",
            "iam");

        var signed = AwsSignatureV4.Sign(request, Credentials(), _timestamp);

        Assert.EndsWith("SignedHeaders=content-type;host;x-amz-date, Signature=5d672d79c15b13162d9279b0855cfba6789a8edb4c82c400e06b5924a6f2b5d7", signed.Authorization, StringComparison.Ordinal);
        Assert.Equal("f536975d06c0309214f805bb90ccff089219ecd68b2577efef23edd43b7e1a59", signed.StringToSign.Split('\n')[3]);
    }

    [Theory(DisplayName = "AWS SigV4 documentation example: derived signing keys")]
    [InlineData("20120215", "f4780e2d9f65fa895f9c67b32ce1baf0b0d8a43505a000a1a9e090d414db404d")]
    [InlineData("20150830", "c4afb1cc5771d871763a393e44b703571b55cc28424d1a5e86da6ed3c154a4b9")]
    public void Derives_signing_keys(string date, string expected) =>
        Assert.Equal(expected, Convert.ToHexStringLower(AwsSignatureV4.SigningKey(Secret, date, "us-east-1", "iam")));

    [Fact(DisplayName = "AWS SigV4 adds and signs the session token")]
    public void Signs_session_token()
    {
        var request = new AwsSigningRequest("POST", "/", [], [new("Host", "sts.us-east-1.amazonaws.com")], null, "us-east-1", "sts");

        var signed = AwsSignatureV4.Sign(request, Credentials() with { SessionToken = "token" }, _timestamp);

        Assert.Contains(new KeyValuePair<string, string>("X-Amz-Security-Token", "token"), signed.Headers);
        Assert.Contains("SignedHeaders=host;x-amz-date;x-amz-security-token,", signed.Authorization, StringComparison.Ordinal);
    }

    [Theory(DisplayName = "AWS SigV4 canonical paths keep the reference library's escaping")]
    [InlineData("/2015-03-31/functions/arn:aws:lambda:us-east-1:123456789012:function:fn/invocations", "/2015-03-31/functions/arn%3Aaws%3Alambda%3Aus-east-1%3A123456789012%3Afunction%3Afn/invocations")]
    [InlineData("/a/./b//c/", "/a/b/c/")]
    [InlineData("", "/")]
    public void Canonicalizes_paths(string path, string expected) =>
        Assert.Equal(expected, AwsUriEncoding.CanonicalPath(path));

    private static AwsCredentials Credentials() => new(AccessKey, Secret, null, DateTimeOffset.MaxValue);
}
