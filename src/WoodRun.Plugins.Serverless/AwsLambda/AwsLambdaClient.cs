using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Pdk.Aws;

namespace WoodRun.Plugins.Serverless.AwsLambda;

internal sealed class AwsLambdaClient(AwsEndpoint endpoint, AwsHttpSender sender, IAwsCredentialSource credentials, TimeSpan timeout)
{
    private const string OperationPrefix = "Lambda:invoke()";
    private const string Service = "lambda";
    private const string PathPrefix = "/2015-03-31/functions/";
    private const string PathSuffix = "/invocations";
    private const int MaximumFunctionNameLength = 170;
    private const int MaximumQualifierLength = 128;

    public async ValueTask<AwsLambdaInvocation> InvokeAsync(AwsLambdaConfig config, string payload, CancellationToken cancellationToken)
    {
        var functionName = Validate(config);
        var resolved = await credentials.FetchAsync(cancellationToken);
        if (resolved.Credentials is not { } signing)
        {
            throw new AwsLambdaInvocationException("failed to sign request: failed to get credentials: " + resolved.Error);
        }

        var body = Encoding.UTF8.GetBytes(payload);
        var (path, query) = PathAndQuery(functionName, config.Qualifier);
        var request = new AwsHttpRequest
        {
            Method = HttpMethod.Post.Method,
            Endpoint = endpoint,
            Path = path,
            Query = query,
            Headers =
            [
                new("X-Amz-Invocation-Type", config.InvocationType),
                new("X-Amz-Log-Type", config.LogType),
                new("Content-Length", body.Length.ToString(CultureInfo.InvariantCulture)),
            ],
            Body = body,
            Service = Service,
            Timeout = timeout,
        };
        var result = await sender.SendAsync(request, signing, cancellationToken);
        if (result.Response is not { } response)
        {
            throw new AwsLambdaInvocationException(OperationPrefix + " " + result.Error);
        }

        var headers = ServerlessResponseHeaders.From(response.Headers);
        var contentType = headers.FindIgnoringCase("Content-Type") is JsonValue text && text.GetValueKind() == JsonValueKind.String ? text.GetValue<string>() : null;
        return new AwsLambdaInvocation(response.Status, headers, AwsLambdaContent.FromBody(response.Body, contentType));
    }

    private static string Validate(AwsLambdaConfig config)
    {
        var error = config.FunctionName switch
        {
            null => "params.FunctionName: missing required value",
            { Length: 0 } => "params.FunctionName: minimum length of 1",
            { Length: > MaximumFunctionNameLength } => "params.FunctionName: maximum length of " + MaximumFunctionNameLength,
            _ => config.Qualifier switch
            {
                { Length: 0 } => "params.Qualifier: minimum length of 1",
                { Length: > MaximumQualifierLength } => "params.Qualifier: maximum length of " + MaximumQualifierLength,
                _ => null,
            },
        };
        return error is null ? config.FunctionName! : throw new AwsLambdaInvocationException(OperationPrefix + " validation error: " + error);
    }

    private static (string Path, IReadOnlyList<KeyValuePair<string, string>> Query) PathAndQuery(string functionName, string? qualifier)
    {
        var full = PathPrefix + AwsUriEncoding.EscapeUri(functionName) + PathSuffix;
        var question = full.IndexOf('?', StringComparison.Ordinal);
        var query = new List<KeyValuePair<string, string>>();
        if (qualifier is not null)
        {
            query.Add(new("Qualifier", qualifier));
        }

        if (question < 0)
        {
            return (full, query);
        }

        query.AddRange(AwsUriEncoding.ParseQuery(full[(question + 1)..]));
        return (full[..question], query);
    }
}
