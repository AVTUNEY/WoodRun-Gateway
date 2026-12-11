namespace WoodRun.Pdk.Aws;

internal sealed class AwsAssumeRoleCredentials(AwsStsClient sts, string roleArn, string sessionName) : IAwsCredentialSource
{
    public ValueTask<AwsCredentialResult> FetchAsync(CancellationToken cancellationToken) =>
        sts.AssumeRoleAsync(roleArn, sessionName, cancellationToken);
}
