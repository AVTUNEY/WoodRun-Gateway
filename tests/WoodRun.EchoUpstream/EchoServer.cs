using System.Net;
using System.Net.Sockets;

namespace WoodRun.EchoUpstream;

public sealed class EchoServer(int port = 0) : IAsyncDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Any, port);
    private readonly CancellationTokenSource _stopping = new();
    private Task? _acceptLoop;

    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    public void Start()
    {
        _listener.Start();
        _acceptLoop = AcceptLoopAsync(_stopping.Token);
    }

    public async ValueTask DisposeAsync()
    {
        await _stopping.CancelAsync();
        _listener.Stop();
        if (_acceptLoop is not null)
        {
            await _acceptLoop.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }

        _stopping.Dispose();
    }

    private async Task AcceptLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var client = await _listener.AcceptTcpClientAsync(cancellationToken);
            _ = ServeAsync(client, cancellationToken);
        }
    }

    private static async Task ServeAsync(TcpClient client, CancellationToken cancellationToken)
    {
        using (client)
        {
            client.NoDelay = true;
            var stream = client.GetStream();
            var reader = new RawConnectionReader(stream);
            try
            {
                while (await EchoRequestParser.ReadAsync(reader, cancellationToken) is { } request)
                {
                    var endpoint = Endpoint(request);
                    if (endpoint is not null)
                    {
                        await endpoint(stream, request, cancellationToken);
                        continue;
                    }

                    await EchoResponseWriter.WriteAsync(stream, request, cancellationToken);
                    if (request.WantsClose())
                    {
                        return;
                    }
                }
            }
            catch (Exception exception) when (exception is IOException or OperationCanceledException or InvalidDataException)
            {
            }
        }
    }

    private static Func<Stream, EchoRequest, CancellationToken, Task>? Endpoint(EchoRequest request)
    {
        if (request.Target.StartsWith(TraceSink.PathPrefix, StringComparison.Ordinal))
        {
            return TraceSink.WriteAsync;
        }

        if (LlmEndpoint.Accepts(request))
        {
            return LlmEndpoint.WriteAsync;
        }

        return LogSink.Accepts(request) ? LogSink.WriteAsync : null;
    }
}
