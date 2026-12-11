namespace WoodRun.Plugins.Serverless.AwsLambda;

internal sealed record AwsLambdaProxyResult(AwsLambdaProxyResponse? Response, string? Error)
{
    public static AwsLambdaProxyResult Ok(AwsLambdaProxyResponse response) => new(response, null);

    public static AwsLambdaProxyResult Fail(string error) => new(null, error);
}
