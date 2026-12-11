using System.Globalization;
using WoodRun.Pdk.Aws;

namespace WoodRun.Llm.Drivers.Bedrock;

internal static class BedrockSigner
{
    public const string Service = "bedrock";

    private const int HttpsPort = 443;
    private const string HostHeader = "Host";
    private const string SignFailed = "failed to sign AWS request: ";

    public static async ValueTask<LlmResult<IReadOnlyList<KeyValuePair<string, string>>>> SignAsync(BedrockIdentity identity, string method, LlmUrl url, byte[] body, TimeProvider time, CancellationToken cancellationToken)
    {
        var fetched = await identity.Credentials.FetchAsync(cancellationToken);
        if (fetched.Credentials is not { } credentials)
        {
            return LlmResults.Fail<IReadOnlyList<KeyValuePair<string, string>>>(SignFailed + "failed to get credentials: " + fetched.Error);
        }

        var port = url.Port ?? HttpsPort;
        var host = port == HttpsPort ? url.Host : string.Concat(url.Host, ":", port.ToString(CultureInfo.InvariantCulture));
        var request = new AwsSigningRequest(method, url.Path ?? "/", [], [new(HostHeader, host)], body, identity.Region, Service);
        try
        {
            var signature = AwsSignatureV4.Sign(request, credentials, time.GetUtcNow());
            return LlmResults.Ok<IReadOnlyList<KeyValuePair<string, string>>>(Headers(signature));
        }
        catch (InvalidOperationException exception)
        {
            return LlmResults.Fail<IReadOnlyList<KeyValuePair<string, string>>>(SignFailed + exception.Message);
        }
    }

    private static List<KeyValuePair<string, string>> Headers(AwsSignature signature)
    {
        var headers = new List<KeyValuePair<string, string>> { new(AwsSignatureV4.AuthorizationHeader, signature.Authorization) };
        foreach (var (name, value) in signature.Headers)
        {
            if (name is AwsSignatureV4.SecurityTokenHeader or AwsSignatureV4.DateHeader)
            {
                headers.Add(new(name, value));
            }
        }

        return headers;
    }
}
