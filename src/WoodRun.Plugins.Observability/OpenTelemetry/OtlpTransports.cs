using WoodRun.Plugins.Observability.Zipkin;

namespace WoodRun.Plugins.Observability.OpenTelemetry;

internal sealed class OtlpTransports : IDisposable
{
    private const int MaximumClients = 16;

    private readonly Lock _lock = new();
    private readonly Dictionary<(double Connect, double Send, double Read), HttpMessageInvoker> _clients = [];

    public HttpMessageInvoker? Shared(OpenTelemetryConfig config)
    {
        var key = (config.ConnectTimeout, config.SendTimeout, config.ReadTimeout);
        lock (_lock)
        {
            if (_clients.TryGetValue(key, out var existing))
            {
                return existing;
            }

            if (_clients.Count == MaximumClients)
            {
                return null;
            }

            var client = Create(config);
            _clients.Add(key, client);
            return client;
        }
    }

    public static HttpMessageInvoker Create(OpenTelemetryConfig config) => ZipkinConnector.Client(config.ConnectTimeout, config.SendTimeout, config.ReadTimeout);

    public void Dispose()
    {
        lock (_lock)
        {
            foreach (var client in _clients.Values)
            {
                client.Dispose();
            }

            _clients.Clear();
        }
    }
}
