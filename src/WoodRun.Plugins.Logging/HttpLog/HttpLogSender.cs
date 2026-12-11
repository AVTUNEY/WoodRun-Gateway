using System.Net.Http.Headers;
using System.Text;

namespace WoodRun.Plugins.Logging.HttpLog;

internal sealed class HttpLogSender(HttpLogConfig config, HttpMessageInvoker client)
{
    private readonly Uri _endpoint = new(config.HttpEndpoint);

    public async ValueTask<string?> SendAsync(IReadOnlyList<string> entries, CancellationToken cancellationToken)
    {
        var payload = config.Queue.MaxBatchSize == 1 ? entries[0] : "[" + string.Join(',', entries) + "]";
        using var request = new HttpRequestMessage(new HttpMethod(config.Method), Target())
        {
            Content = new ByteArrayContent(Encoding.UTF8.GetBytes(payload)),
        };
        request.Content.Headers.TryAddWithoutValidation("Content-Type", config.ContentType);
        if (_endpoint.UserInfo.Length > 0)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(Uri.UnescapeDataString(_endpoint.UserInfo))));
        }

        foreach (var (name, value) in config.Headers ?? new Dictionary<string, string>())
        {
            if (!request.Headers.Contains(name))
            {
                request.Headers.TryAddWithoutValidation(name, value);
            }
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromMilliseconds(config.Timeout));
        using var response = await client.SendAsync(request, timeout.Token);
        if ((int)response.StatusCode < 300)
        {
            return null;
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        return $"request to {_endpoint.Host}:{_endpoint.Port} returned status code {(int)response.StatusCode} and body {body}";
    }

    private Uri Target() => new UriBuilder(_endpoint.Scheme, _endpoint.Host, _endpoint.Port, _endpoint.AbsolutePath).Uri;
}
