using System.Net;
using WoodRun.Pdk.Aws;

namespace WoodRun.Pdk.Tests.Aws;

public sealed class AwsStsTests
{
    private const string RoleArn = "arn:aws:iam::123456789012:role/lambda";
    private const string AssumeRoleXml = """<AssumeRoleResponse xmlns="https://sts.amazonaws.com/doc/2011-06-15/"><AssumeRoleResult><Credentials><AccessKeyId>ASIAROLE</AccessKeyId><SecretAccessKey>role-secret</SecretAccessKey><SessionToken>role-token</SessionToken><Expiration>2030-01-01T01:00:00Z</Expiration></Credentials></AssumeRoleResult></AssumeRoleResponse>""";
    private const string WebIdentityXml = """<AssumeRoleWithWebIdentityResponse><AssumeRoleWithWebIdentityResult><Credentials><AccessKeyId>ASIAWEB</AccessKeyId><SecretAccessKey>web-secret</SecretAccessKey><SessionToken>web-token</SessionToken><Expiration>2030-01-01T01:00:00Z</Expiration></Credentials></AssumeRoleWithWebIdentityResult></AssumeRoleWithWebIdentityResponse>""";

    private static readonly AwsManualTime _time = new(new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero));

    [Theory(DisplayName = "AWS STS endpoint resolution follows the reference region rules")]
    [InlineData("us-east-1", null, true, "sts.us-east-1.amazonaws.com", "us-east-1")]
    [InlineData("eu-west-1", null, false, "sts.amazonaws.com", "us-east-1")]
    [InlineData("cn-north-1", null, true, "sts.cn-north-1.amazonaws.com.cn", "cn-north-1")]
    [InlineData("us-gov-west-1", null, true, "sts.us-gov-west-1.amazonaws.com", "us-gov-west-1")]
    [InlineData("us-east-1", "https://vpce-1.sts.us-east-1.vpce.amazonaws.com", true, "vpce-1.sts.us-east-1.vpce.amazonaws.com", "us-east-1")]
    [InlineData("us-east-1", "https://sts.amazonaws.com", true, "sts.us-east-1.amazonaws.com", "us-east-1")]
    public void Resolves_endpoints(string region, string? explicitEndpoint, bool regional, string host, string signingRegion)
    {
        var (endpoint, error) = AwsStsEndpoints.Resolve(region, explicitEndpoint, regional);

        Assert.Null(error);
        Assert.Equal((host, signingRegion, 443, true), (endpoint!.Host, endpoint.SigningRegion, endpoint.Port, endpoint.Tls));
    }

    [Fact(DisplayName = "AWS STS regional endpoints reject custom endpoints outside amazonaws.com like the reference library")]
    public void Rejects_custom_endpoint_with_regional_injection() =>
        Assert.NotNull(AwsStsEndpoints.Resolve("us-east-1", "http://localhost:4566", regional: true).Error);

    [Fact(DisplayName = "AWS STS AssumeRole is signed with the master credentials")]
    public async Task Assumes_role()
    {
        using var handler = new AwsStubHandler(static _ => (HttpStatusCode.OK, AssumeRoleXml));
        var (endpoint, _) = AwsStsEndpoints.Resolve("us-east-1", null, regional: true);
        var sts = new AwsStsClient(endpoint!, new AwsHttpSender(handler.Invoker(), _time), new AwsStaticCredentials("AKID", "secret", _time));

        var result = await sts.AssumeRoleAsync(RoleArn, "woodrun", CancellationToken.None);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("?Action=AssumeRole&Version=2011-06-15&RoleArn=arn%3Aaws%3Aiam%3A%3A123456789012%3Arole%2Flambda&RoleSessionName=woodrun", request.RequestUri!.Query);
        Assert.StartsWith("AWS4-HMAC-SHA256 Credential=AKID/20300101/us-east-1/sts/aws4_request, SignedHeaders=host;x-amz-date,", request.Headers.GetValues("Authorization").Single(), StringComparison.Ordinal);
        Assert.Equal(("ASIAROLE", "role-secret", "role-token"), (result.Credentials!.AccessKeyId, result.Credentials.SecretAccessKey, result.Credentials.SessionToken));
    }

    [Fact(DisplayName = "AWS STS AssumeRoleWithWebIdentity is unsigned and reads the token file")]
    public async Task Assumes_role_with_web_identity()
    {
        using var handler = new AwsStubHandler(static _ => (HttpStatusCode.OK, WebIdentityXml));
        var (endpoint, _) = AwsStsEndpoints.Resolve("us-east-1", null, regional: true);
        var environment = AwsEnvironments.With(
            new Dictionary<string, string> { ["AWS_WEB_IDENTITY_TOKEN_FILE"] = "/var/token", ["AWS_ROLE_ARN"] = RoleArn },
            new Dictionary<string, string> { ["/var/token"] = "jwt" });
        var credentials = new AwsWebIdentityCredentials(environment, new AwsStsClient(endpoint!, new AwsHttpSender(handler.Invoker(), _time), null));

        var result = await credentials.FetchAsync(CancellationToken.None);

        var request = Assert.Single(handler.Requests);
        Assert.False(request.Headers.Contains("Authorization"));
        Assert.Contains("WebIdentityToken=jwt", request.RequestUri!.Query, StringComparison.Ordinal);
        Assert.Contains("RoleSessionName=session%40lua-resty-aws", request.RequestUri.Query, StringComparison.Ordinal);
        Assert.Equal("ASIAWEB", result.Credentials!.AccessKeyId);
    }
}
