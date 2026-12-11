namespace WoodRun.Pdk.Aws;

internal sealed class AwsEnvironmentCredentials(AwsEnvironment environment, string prefix, TimeProvider time) : IAwsCredentialSource
{
    public ValueTask<AwsCredentialResult> FetchAsync(CancellationToken cancellationToken)
    {
        if (environment.Get(prefix + "_ACCESS_KEY_ID") is not { } accessKey)
        {
            return ValueTask.FromResult(AwsCredentialResult.Fail("Couldn't find " + prefix + "_ACCESS_KEY_ID env variable"));
        }

        var credentials = new AwsCredentials(
            accessKey,
            environment.Get(prefix + "_SECRET_ACCESS_KEY"),
            environment.Get(prefix + "_SESSION_TOKEN"),
            time.GetUtcNow() + AwsCredentials.StaticLifetime);
        return ValueTask.FromResult(AwsCredentialResult.Ok(credentials));
    }
}
