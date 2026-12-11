namespace WoodRun.Pdk.Aws;

internal sealed class AwsStaticCredentials(string accessKeyId, string? secretAccessKey, TimeProvider time) : IAwsCredentialSource
{
    public ValueTask<AwsCredentialResult> FetchAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult(AwsCredentialResult.Ok(new AwsCredentials(accessKeyId, secretAccessKey, null, time.GetUtcNow() + AwsCredentials.StaticLifetime)));
}
