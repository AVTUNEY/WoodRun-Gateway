using System.Collections.Concurrent;
using System.Net;
using System.Text;

namespace WoodRun.Llm.Client;

public sealed class LlmHttp : IDisposable
{
    private const string RequestFailed = "request failed: ";
    private const int MaximumClients = 1000;
    private const string TimeoutError = "timeout";

    private readonly ConcurrentDictionary<(bool Verify, string? Proxy), HttpMessageInvoker> _clients = new();

    public async ValueTask<LlmHttpResponse> SendAsync(string url, string body, string method, IReadOnlyList<KeyValuePair<string, string>> headers, LlmHttpOptions options, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(headers);
        ArgumentNullException.ThrowIfNull(options);
        using var request = new HttpRequestMessage(new HttpMethod(method), url) { Content = new ByteArrayContent(Encoding.UTF8.GetBytes(body)) };
        foreach (var (name, value) in headers)
        {
            if (!request.Headers.TryAddWithoutValidation(name, value))
            {
                request.Content.Headers.TryAddWithoutValidation(name, value);
            }
        }

        using var timeout = Timeout(options, cancellationToken);
        try
        {
            using var response = await ClientFor(options, request.RequestUri!).SendAsync(request, timeout.Token);
            var text = await response.Content.ReadAsStringAsync(timeout.Token);
            return new LlmHttpResponse((int)response.StatusCode, text, null);
        }
        catch (HttpRequestException exception)
        {
            return new LlmHttpResponse(0, null, RequestFailed + exception.Message);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new LlmHttpResponse(0, null, RequestFailed + TimeoutError);
        }
    }

    public async ValueTask<LlmHttpExchange> ExchangeAsync(HttpRequestMessage request, LlmHttpOptions options, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(options);
        using var timeout = Timeout(options, cancellationToken);
        try
        {
            using var response = await ClientFor(options, request.RequestUri!).SendAsync(request, timeout.Token);
            var body = await response.Content.ReadAsByteArrayAsync(timeout.Token);
            return new LlmHttpExchange((int)response.StatusCode, body, Headers(response));
        }
        catch (HttpRequestException exception)
        {
            return LlmHttpExchange.Failed(exception.Message, IsConnectFailure(exception.HttpRequestError));
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return LlmHttpExchange.Failed(TimeoutError, connectFailed: false);
        }
    }

    public void Dispose()
    {
        foreach (var client in _clients.Values)
        {
            client.Dispose();
        }

        _clients.Clear();
    }

    private static CancellationTokenSource Timeout(LlmHttpOptions options, CancellationToken cancellationToken)
    {
        var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        if (options.Timeout is { } limit)
        {
            timeout.CancelAfter(limit);
        }

        return timeout;
    }

    private static List<KeyValuePair<string, string>> Headers(HttpResponseMessage response)
    {
        var headers = new List<KeyValuePair<string, string>>();
        foreach (var (name, values) in response.Headers.NonValidated)
        {
            foreach (var value in values)
            {
                headers.Add(new(name, value));
            }
        }

        foreach (var (name, values) in response.Content.Headers.NonValidated)
        {
            foreach (var value in values)
            {
                headers.Add(new(name, value));
            }
        }

        return headers;
    }

    private static bool IsConnectFailure(HttpRequestError error) =>
        error is HttpRequestError.ConnectionError or HttpRequestError.NameResolutionError or HttpRequestError.SecureConnectionError;

    private HttpMessageInvoker ClientFor(LlmHttpOptions options, Uri uri)
    {
        var proxy = uri.Scheme == Uri.UriSchemeHttps ? options.HttpsProxy : options.HttpProxy;
        var key = (options.HttpsVerify, proxy);
        if (_clients.TryGetValue(key, out var client))
        {
            return client;
        }

        if (_clients.Count >= MaximumClients)
        {
            _clients.Clear();
        }

        return _clients.GetOrAdd(key, static key => new HttpMessageInvoker(CreateHandler(key.Verify, key.Proxy)));
    }

    private static SocketsHttpHandler CreateHandler(bool verify, string? proxy)
    {
        var handler = new SocketsHttpHandler
        {
            PooledConnectionIdleTimeout = TimeSpan.FromSeconds(60),
            UseProxy = proxy is not null,
            AllowAutoRedirect = false,
            UseCookies = false,
        };
        if (proxy is not null)
        {
            handler.Proxy = new WebProxy(proxy);
        }

        if (!verify)
        {
            handler.SslOptions.RemoteCertificateValidationCallback = static (_, certificate, _, _) => certificate is not null;
        }

        return handler;
    }
}
