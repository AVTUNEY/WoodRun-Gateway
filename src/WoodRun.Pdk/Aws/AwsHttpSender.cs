using System.Net;
using System.Net.Http.Headers;

namespace WoodRun.Pdk.Aws;

public sealed class AwsHttpSender(HttpMessageInvoker invoker, TimeProvider time)
{
    private const string HostHeader = "Host";

    public async ValueTask<AwsHttpResult> SendAsync(AwsHttpRequest request, AwsCredentials? credentials, CancellationToken cancellationToken)
    {
        var headers = new List<KeyValuePair<string, string>>([new(HostHeader, request.Endpoint.HostHeader), .. request.Headers]);
        var signed = credentials is null
            ? Unsigned(headers)
            : AwsSignatureV4.Sign(new AwsSigningRequest(request.Method, request.Path, request.Query, headers, request.Body, request.Endpoint.SigningRegion, request.Service), credentials, time.GetUtcNow()).Headers;
        using var message = Message(request, signed);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(request.Timeout);
        try
        {
            using var response = await invoker.SendAsync(message, timeout.Token);
            var body = HasBody(response.StatusCode, request.Method) ? await response.Content.ReadAsByteArrayAsync(timeout.Token) : null;
            return AwsHttpResult.Ok(new AwsHttpResponse((int)response.StatusCode, AwsHttpResponse.ReadHeaders(response), body));
        }
        catch (HttpRequestException exception)
        {
            return AwsHttpResult.Fail($"failed to connect to '{request.Endpoint.Scheme}://{request.Endpoint.Host}:{request.Endpoint.Port}': {exception.Message}");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return AwsHttpResult.Fail($"failed sending request to '{request.Endpoint.Host}:{request.Endpoint.Port}': timeout");
        }
    }

    private KeyValuePair<string, string>[] Unsigned(List<KeyValuePair<string, string>> headers) =>
        [new(AwsSignatureV4.DateHeader, AwsSignatureV4.Timestamp(time.GetUtcNow())), .. headers];

    private static HttpRequestMessage Message(AwsHttpRequest request, IReadOnlyList<KeyValuePair<string, string>> headers)
    {
        var query = request.Query.Count == 0 ? "" : "?" + AwsUriEncoding.EncodeArgs(request.Query);
        var endpoint = request.Endpoint;
        var message = new HttpRequestMessage(new HttpMethod(request.Method), new Uri($"{endpoint.Scheme}://{endpoint.Host}:{endpoint.Port}{request.Path}{query}"))
        {
            Version = HttpVersion.Version11,
            VersionPolicy = HttpVersionPolicy.RequestVersionExact,
        };
        if (request.Body is { } body)
        {
            message.Content = new ByteArrayContent(body);
        }

        foreach (var (name, value) in headers)
        {
            AddHeader(message, name, value);
        }

        return message;
    }

    private static void AddHeader(HttpRequestMessage message, string name, string value)
    {
        if (string.Equals(name, HostHeader, StringComparison.OrdinalIgnoreCase))
        {
            message.Headers.Host = value;
        }
        else if (string.Equals(name, "Content-Length", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }
        else if (string.Equals(name, "Content-Type", StringComparison.OrdinalIgnoreCase))
        {
            message.Content ??= new ByteArrayContent([]);
            message.Content.Headers.ContentType = MediaTypeHeaderValue.Parse(value);
        }
        else
        {
            message.Headers.TryAddWithoutValidation(name, value);
        }
    }

    private static bool HasBody(HttpStatusCode status, string method) =>
        status is not (HttpStatusCode.NoContent or HttpStatusCode.NotModified) && (int)status >= 200 && !string.Equals(method, HttpMethod.Head.Method, StringComparison.OrdinalIgnoreCase);
}
