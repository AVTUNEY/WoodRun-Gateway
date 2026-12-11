namespace WoodRun.Pdk.Aws;

public sealed record AwsHttpRequest
{
    public required string Method { get; init; }

    public required AwsEndpoint Endpoint { get; init; }

    public required string Path { get; init; }

    public IReadOnlyList<KeyValuePair<string, string>> Query { get; init; } = [];

    public IReadOnlyList<KeyValuePair<string, string>> Headers { get; init; } = [];

    public byte[]? Body { get; init; }

    public required string Service { get; init; }

    public TimeSpan Timeout { get; init; } = TimeSpan.FromMilliseconds(60000);
}
