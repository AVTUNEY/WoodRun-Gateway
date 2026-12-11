using WoodRun.Pdk.Aws;

namespace WoodRun.Pdk.Tests.Aws;

internal sealed class AwsCountingSource(Func<AwsCredentials> next) : IAwsCredentialSource
{
    public ValueTask<AwsCredentialResult> FetchAsync(CancellationToken cancellationToken) => ValueTask.FromResult(AwsCredentialResult.Ok(next()));
}
