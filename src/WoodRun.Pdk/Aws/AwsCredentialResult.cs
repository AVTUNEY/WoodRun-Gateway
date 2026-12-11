namespace WoodRun.Pdk.Aws;

public sealed record AwsCredentialResult(AwsCredentials? Credentials, string? Error)
{
    public static AwsCredentialResult Ok(AwsCredentials credentials) => new(credentials, null);

    public static AwsCredentialResult Fail(string error) => new(null, error);
}
