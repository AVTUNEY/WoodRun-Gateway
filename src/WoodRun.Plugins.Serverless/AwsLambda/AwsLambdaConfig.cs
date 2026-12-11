using System.Text.Json.Serialization;

namespace WoodRun.Plugins.Serverless.AwsLambda;

internal sealed record AwsLambdaConfig
{
    public double Timeout { get; init; } = 60000;

    public double Keepalive { get; init; } = 60000;

    public string? AwsKey { get; init; }

    public string? AwsSecret { get; init; }

    public string? AwsAssumeRoleArn { get; init; }

    public string AwsRoleSessionName { get; init; } = AwsLambdaSchema.DefaultRoleSessionName;

    public string? AwsStsEndpointUrl { get; init; }

    public string? AwsRegion { get; init; }

    public string? FunctionName { get; init; }

    public string? Qualifier { get; init; }

    public string InvocationType { get; init; } = "RequestResponse";

    public string LogType { get; init; } = "Tail";

    public string? Host { get; init; }

    public int? Port { get; init; } = 443;

    public bool DisableHttps { get; init; }

    public int? UnhandledStatus { get; init; }

    public bool ForwardRequestMethod { get; init; }

    public bool ForwardRequestUri { get; init; }

    public bool ForwardRequestHeaders { get; init; }

    public bool ForwardRequestBody { get; init; }

    public bool IsProxyIntegration { get; init; }

    public bool AwsgatewayCompatible { get; init; }

    public string? ProxyUrl { get; init; }

    public bool SkipLargeBodies { get; init; } = true;

    [JsonPropertyName("base64_encode_body")]
    public bool Base64EncodeBody { get; init; } = true;

    public string AwsImdsProtocolVersion { get; init; } = "v1";

    public string EmptyArraysMode { get; init; } = AwsLambdaSchema.LegacyEmptyArrays;

    public bool ForwardsRequest => ForwardRequestBody || ForwardRequestHeaders || ForwardRequestMethod || ForwardRequestUri;
}
