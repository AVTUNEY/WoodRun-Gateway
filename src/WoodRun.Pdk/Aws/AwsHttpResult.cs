namespace WoodRun.Pdk.Aws;

public sealed record AwsHttpResult(AwsHttpResponse? Response, string? Error)
{
    public static AwsHttpResult Ok(AwsHttpResponse response) => new(response, null);

    public static AwsHttpResult Fail(string error) => new(null, error);
}
