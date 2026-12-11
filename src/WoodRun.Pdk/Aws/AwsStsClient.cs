using System.Globalization;
using System.Text;
using System.Xml.Linq;

namespace WoodRun.Pdk.Aws;

internal sealed class AwsStsClient(AwsEndpoint endpoint, AwsHttpSender sender, IAwsCredentialSource? masterCredentials)
{
    private const string Service = "sts";
    private const string ApiVersion = "2011-06-15";
    private const int Ok = 200;

    public ValueTask<AwsCredentialResult> AssumeRoleAsync(string roleArn, string sessionName, CancellationToken cancellationToken) =>
        CallAsync("AssumeRole", [new("RoleArn", roleArn), new("RoleSessionName", sessionName)], cancellationToken);

    public ValueTask<AwsCredentialResult> AssumeRoleWithWebIdentityAsync(string roleArn, string sessionName, string token, CancellationToken cancellationToken) =>
        CallAsync("AssumeRoleWithWebIdentity", [new("RoleArn", roleArn), new("RoleSessionName", sessionName), new("WebIdentityToken", token)], cancellationToken);

    private async ValueTask<AwsCredentialResult> CallAsync(string action, KeyValuePair<string, string>[] parameters, CancellationToken cancellationToken)
    {
        AwsCredentials? signing = null;
        if (masterCredentials is not null)
        {
            var master = await masterCredentials.FetchAsync(cancellationToken);
            if (master.Credentials is not { } credentials)
            {
                return AwsCredentialResult.Fail("Request for token data failed: failed to sign request: failed to get credentials: " + master.Error);
            }

            signing = credentials;
        }

        var request = new AwsHttpRequest
        {
            Method = HttpMethod.Post.Method,
            Endpoint = endpoint,
            Path = "/",
            Query = [new("Action", action), new("Version", ApiVersion), .. parameters],
            Service = Service,
        };
        var result = await sender.SendAsync(request, signing, cancellationToken);
        return result.Response is { } response ? Parse(response, action + "Result") : AwsCredentialResult.Fail("Request for token data failed: STS:" + char.ToLowerInvariant(action[0]) + action[1..] + "() " + result.Error);
    }

    private static AwsCredentialResult Parse(AwsHttpResponse response, string resultElement)
    {
        var body = Encoding.UTF8.GetString(response.Body ?? []);
        if (response.Status != Ok)
        {
            return AwsCredentialResult.Fail($"request for token returned '{response.Status}': {body}");
        }

        var root = XDocument.Parse(body).Root ?? throw new FormatException("failed to parse response body");
        var credentials = Child(Child(root, resultElement), "Credentials");
        return AwsCredentialResult.Ok(new AwsCredentials(
            Child(credentials, "AccessKeyId").Value,
            Child(credentials, "SecretAccessKey").Value,
            Child(credentials, "SessionToken").Value,
            DateTimeOffset.Parse(Child(credentials, "Expiration").Value, CultureInfo.InvariantCulture)));
    }

    private static XElement Child(XElement parent, string name) =>
        parent.Elements().FirstOrDefault(element => element.Name.LocalName == name) ?? throw new FormatException("missing element " + name);
}
