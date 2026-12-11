namespace WoodRun.Pdk.Aws;

public interface IAwsCredentialSource
{
    ValueTask<AwsCredentialResult> FetchAsync(CancellationToken cancellationToken);
}
