using System.Net.WebSockets;
using System.Text.Json.Nodes;

namespace WoodRun.Clustering;

internal sealed class MessageSocket(WebSocket socket, int maxPayload) : IDisposable
{
    private const int ChunkSize = 64 * 1024;

    private readonly SemaphoreSlim _sending = new(1, 1);

    public WebSocketState State => socket.State;

    public async Task SendAsync(byte[] message, CancellationToken cancellationToken)
    {
        await _sending.WaitAsync(cancellationToken);
        try
        {
            await socket.SendAsync(message, WebSocketMessageType.Binary, endOfMessage: true, cancellationToken);
        }
        finally
        {
            _sending.Release();
        }
    }

    public Task SendAsync(JsonObject message, CancellationToken cancellationToken) => SendAsync(ClusterProtocol.Encode(message), cancellationToken);

    public async Task<JsonObject?> ReceiveAsync(TimeSpan timeout, CancellationToken cancellationToken)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(timeout);
        using var buffer = new MemoryStream();
        var chunk = new byte[ChunkSize];
        while (true)
        {
            var result = await socket.ReceiveAsync(chunk, limit.Token);
            if (result.MessageType == WebSocketMessageType.Close || buffer.Length + result.Count > maxPayload)
            {
                return null;
            }

            buffer.Write(chunk, 0, result.Count);
            if (result.EndOfMessage)
            {
                return ClusterProtocol.Decode(buffer.ToArray());
            }
        }
    }

    public async Task CloseAsync()
    {
        if (socket.State is WebSocketState.Open or WebSocketState.CloseReceived)
        {
            using var timeout = new CancellationTokenSource(ClusterProtocol.HandshakeTimeout);
            await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, timeout.Token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    public void Dispose()
    {
        _sending.Dispose();
        socket.Dispose();
    }
}
