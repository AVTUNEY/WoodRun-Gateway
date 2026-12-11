using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Sockets;

namespace WoodRun.Plugins.Observability.Zipkin;

internal sealed class ZipkinSender(ZipkinConfig config, HttpMessageInvoker client, ZipkinLog log)
{
    private const string ContentType = "application/json";
    private const string RequestFailed = "zipkin request failed: ";
    private const string UnexpectedResponse = "zipkin server responded unexpectedly: ";
    private const string Timeout = "timeout";
    private const string ConnectionRefused = "connection refused";
    private const int MinimumSuccess = 200;
    private const int MaximumSuccess = 299;

    private readonly ZipkinSpanWriter _writer = new(config.LocalServiceName, config.DefaultServiceName);

    public async ValueTask<string?> SendAsync(IReadOnlyList<ZipkinSpan> entries, CancellationToken cancellationToken)
    {
        if (config.HttpEndpoint is not { } endpoint)
        {
            return null;
        }

        log.BatchSize(entries.Count);
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint) { Content = new ByteArrayContent(_writer.Write(entries)) };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue(ContentType);
        try
        {
            using var response = await client.SendAsync(request, cancellationToken);
            var status = (int)response.StatusCode;
            return status is >= MinimumSuccess and <= MaximumSuccess
                ? null
                : string.Concat(UnexpectedResponse, status.ToString(CultureInfo.InvariantCulture), " ", response.ReasonPhrase ?? "nil");
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException or TimeoutException or SocketException)
        {
            return string.Concat(RequestFailed, Describe(exception));
        }
    }

    private static string Describe(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is TimeoutException)
            {
                return Timeout;
            }

            if (current is SocketException { SocketErrorCode: SocketError.ConnectionRefused })
            {
                return ConnectionRefused;
            }
        }

        return exception.Message;
    }
}
