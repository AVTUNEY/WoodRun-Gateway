namespace WoodRun.Pdk.Aws;

internal sealed class AwsFailingCredentials(string error) : IAwsCredentialSource
{
    public ValueTask<AwsCredentialResult> FetchAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult(AwsCredentialResult.Fail(error));
}
