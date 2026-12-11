namespace WoodRun.Pdk.Aws;

public sealed record AwsSigningRequest(
    string Method,
    string Path,
    IReadOnlyList<KeyValuePair<string, string>> Query,
    IReadOnlyList<KeyValuePair<string, string>> Headers,
    byte[]? Body,
    string Region,
    string Service);
