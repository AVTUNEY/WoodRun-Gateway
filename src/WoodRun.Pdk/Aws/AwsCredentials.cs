namespace WoodRun.Pdk.Aws;

public sealed record AwsCredentials(string AccessKeyId, string? SecretAccessKey, string? SessionToken, DateTimeOffset Expiration)
{
    public static readonly TimeSpan StaticLifetime = TimeSpan.FromDays(3650);
}
