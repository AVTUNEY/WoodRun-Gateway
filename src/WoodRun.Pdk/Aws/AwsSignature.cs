namespace WoodRun.Pdk.Aws;

public sealed record AwsSignature(
    IReadOnlyList<KeyValuePair<string, string>> Headers,
    string CanonicalRequest,
    string StringToSign,
    string Authorization);
