using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Serverless.AwsLambda;

internal sealed record AwsLambdaDecoded(bool Success, JsonNode? Value, string? Error)
{
    public static AwsLambdaDecoded Ok(JsonNode? value) => new(true, value, null);

    public static AwsLambdaDecoded Fail(string error) => new(false, null, error);
}
