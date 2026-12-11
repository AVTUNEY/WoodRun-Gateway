namespace WoodRun.Pdk.Aws;

internal sealed class AwsCredentialChain(IReadOnlyList<IAwsCredentialSource> providers) : IAwsCredentialSource
{
    public async ValueTask<AwsCredentialResult> FetchAsync(CancellationToken cancellationToken)
    {
        foreach (var provider in providers)
        {
            var result = await provider.FetchAsync(cancellationToken);
            if (result.Credentials is not null)
            {
                return result;
            }
        }

        return AwsCredentialResult.Fail("none of the providers succeeded, no credentials available");
    }
}
