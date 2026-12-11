using System.Text;

namespace WoodRun.Plugins.Traffic.Acme;

internal sealed class AcmeHttp(HttpMessageInvoker invoker, TimeSpan timeout)
{
    public async Task<(AcmeHttpReply? Reply, string? Error)> SendAsync(HttpMethod method, string url, string? body, IReadOnlyList<KeyValuePair<string, string>> headers, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, url);
        if (body is not null)
        {
            request.Content = new StringContent(body, Encoding.UTF8);
            request.Content.Headers.ContentType = null;
        }

        foreach (var (name, value) in headers)
        {
            AddHeader(request, name, value);
        }

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeout);
        try
        {
            using var response = await invoker.SendAsync(request, deadline.Token);
            var text = await response.Content.ReadAsStringAsync(deadline.Token);
            return (new AcmeHttpReply((int)response.StatusCode, text, response.Headers, response.Content.Headers), null);
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException or IOException or InvalidOperationException)
        {
            return (null, exception is OperationCanceledException ? "timeout" : exception.Message);
        }
    }

    private static void AddHeader(HttpRequestMessage request, string name, string value)
    {
        if (string.Equals(name, "Host", StringComparison.OrdinalIgnoreCase))
        {
            request.Headers.Host = value;
            return;
        }

        if (request.Content is not null && name.StartsWith("Content-", StringComparison.OrdinalIgnoreCase))
        {
            request.Content.Headers.Remove(name);
            request.Content.Headers.TryAddWithoutValidation(name, value);
            return;
        }

        request.Headers.TryAddWithoutValidation(name, value);
    }
}
