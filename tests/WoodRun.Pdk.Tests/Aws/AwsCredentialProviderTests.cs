using System.Net;
using WoodRun.Pdk.Aws;

namespace WoodRun.Pdk.Tests.Aws;

public sealed class AwsCredentialProviderTests
{
    private const string MetadataJson = """{"AccessKeyId":"ASIAMETA","SecretAccessKey":"meta-secret","Token":"meta-token","Expiration":"2030-01-01T00:00:00Z"}""";

    private static readonly CancellationToken _token = CancellationToken.None;

    [Fact(DisplayName = "AWS credentials: environment variables")]
    public async Task Reads_environment_credentials()
    {
        var environment = AwsEnvironments.With(new Dictionary<string, string> { ["AWS_ACCESS_KEY_ID"] = "AKID", ["AWS_SECRET_ACCESS_KEY"] = "secret", ["AWS_SESSION_TOKEN"] = "token" });

        var result = await new AwsEnvironmentCredentials(environment, "AWS", TimeProvider.System).FetchAsync(_token);
        var missing = await new AwsEnvironmentCredentials(environment, "AMAZON", TimeProvider.System).FetchAsync(_token);

        Assert.Equal(("AKID", "secret", "token"), (result.Credentials!.AccessKeyId, result.Credentials.SecretAccessKey, result.Credentials.SessionToken));
        Assert.Equal("Couldn't find AMAZON_ACCESS_KEY_ID env variable", missing.Error);
    }

    [Fact(DisplayName = "AWS credentials: shared credentials file profile")]
    public async Task Reads_shared_credentials_file()
    {
        var environment = AwsEnvironments.With(
            new Dictionary<string, string> { ["HOME"] = "/home/test", ["AWS_PROFILE"] = "work" },
            new Dictionary<string, string> { ["/home/test/.aws/credentials"] = "[default]\naws_access_key_id = DEFAULT\n[work]\naws_access_key_id = WORK\naws_secret_access_key = work-secret\n" });

        var result = await new AwsSharedFileCredentials(environment, TimeProvider.System).FetchAsync(_token);

        Assert.Equal(("WORK", "work-secret"), (result.Credentials!.AccessKeyId, result.Credentials.SecretAccessKey));
    }

    [Fact(DisplayName = "AWS credentials: ECS container credentials with relative URI and authorization token")]
    public async Task Reads_container_credentials()
    {
        using var handler = new AwsStubHandler(static _ => (HttpStatusCode.OK, MetadataJson));
        var environment = AwsEnvironments.With(new Dictionary<string, string> { ["AWS_CONTAINER_CREDENTIALS_RELATIVE_URI"] = "/v2/credentials/abc", ["AWS_CONTAINER_AUTHORIZATION_TOKEN"] = "Bearer x" });

        var result = await new AwsContainerCredentials(environment, handler.Invoker()).FetchAsync(_token);

        var request = Assert.Single(handler.Requests);
        Assert.Equal("http://169.254.170.2/v2/credentials/abc", request.RequestUri!.ToString());
        Assert.Equal("Bearer x", request.Headers.Authorization!.ToString());
        Assert.Equal(("ASIAMETA", "meta-token"), (result.Credentials!.AccessKeyId, result.Credentials.SessionToken));
    }

    [Fact(DisplayName = "AWS credentials: ECS full URI over http only allows local hosts")]
    public async Task Rejects_remote_http_container_uri()
    {
        using var handler = new AwsStubHandler(static _ => (HttpStatusCode.OK, MetadataJson));
        var environment = AwsEnvironments.With(new Dictionary<string, string> { ["AWS_CONTAINER_CREDENTIALS_FULL_URI"] = "http://example.test/creds" });

        var result = await new AwsContainerCredentials(environment, handler.Invoker()).FetchAsync(_token);

        Assert.Equal("No URI environment variables found for RemoteCredentials", result.Error);
        Assert.Empty(handler.Requests);
    }

    [Fact(DisplayName = "AWS credentials: EC2 instance metadata with an IMDSv2 session token")]
    public async Task Reads_instance_metadata_with_token()
    {
        using var handler = new AwsStubHandler(static request => request.RequestUri!.AbsolutePath switch
        {
            "/latest/api/token" => (HttpStatusCode.OK, "imds-token"),
            "/latest/meta-data/iam/security-credentials/" => (HttpStatusCode.OK, "my-role"),
            _ => (HttpStatusCode.OK, MetadataJson),
        });

        var result = await new AwsInstanceMetadataCredentials(handler.Invoker()).FetchAsync(_token);

        var requests = handler.Requests.ToArray();
        Assert.Equal(HttpMethod.Put, requests[0].Method);
        Assert.Equal("300", requests[0].Headers.GetValues("X-aws-ec2-metadata-token-ttl-seconds").Single());
        Assert.Equal("http://169.254.169.254/latest/meta-data/iam/security-credentials/my-role", requests[2].RequestUri!.ToString());
        Assert.All(requests[1..], static request => Assert.Equal("imds-token", request.Headers.GetValues("X-aws-ec2-metadata-token").Single()));
        Assert.Equal("ASIAMETA", result.Credentials!.AccessKeyId);
    }

    [Fact(DisplayName = "AWS credentials: EC2 instance metadata falls back to IMDSv1 when no token is issued")]
    public async Task Falls_back_to_imds_v1()
    {
        using var handler = new AwsStubHandler(static request => request.RequestUri!.AbsolutePath switch
        {
            "/latest/api/token" => (HttpStatusCode.Forbidden, ""),
            "/latest/meta-data/iam/security-credentials/" => (HttpStatusCode.OK, "my-role"),
            _ => (HttpStatusCode.OK, MetadataJson),
        });

        var result = await new AwsInstanceMetadataCredentials(handler.Invoker()).FetchAsync(_token);

        Assert.All(handler.Requests.ToArray()[1..], static request => Assert.False(request.Headers.Contains("X-aws-ec2-metadata-token")));
        Assert.Equal("ASIAMETA", result.Credentials!.AccessKeyId);
    }

    [Fact(DisplayName = "AWS credentials: the credential chain returns the first provider that succeeds")]
    public async Task Chain_returns_first_success()
    {
        var chain = new AwsCredentialChain([new AwsFailingCredentials("first"), new AwsStaticCredentials("SECOND", "s", TimeProvider.System)]);
        var empty = new AwsCredentialChain([new AwsFailingCredentials("only")]);

        Assert.Equal("SECOND", (await chain.FetchAsync(_token)).Credentials!.AccessKeyId);
        Assert.Equal("none of the providers succeeded, no credentials available", (await empty.FetchAsync(_token)).Error);
    }

    [Fact(DisplayName = "AWS credentials: cached credentials refresh 15 seconds before they expire")]
    public async Task Cache_refreshes_before_expiry()
    {
        var time = new AwsManualTime(new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var calls = 0;
        using var cache = new AwsCredentialCache(new AwsCountingSource(() => new AwsCredentials("K" + ++calls, "s", null, time.Now.AddMinutes(1))), time);

        await cache.FetchAsync(_token);
        time.Now = time.Now.AddSeconds(44);
        var reused = await cache.FetchAsync(_token);
        time.Now = time.Now.AddSeconds(2);
        var refreshed = await cache.FetchAsync(_token);

        Assert.Equal("K1", reused.Credentials!.AccessKeyId);
        Assert.Equal("K2", refreshed.Credentials!.AccessKeyId);
    }
}
