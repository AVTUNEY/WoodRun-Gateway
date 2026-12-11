using System.IO.Pipelines;

namespace WoodRun.Proxy.Streams;

internal sealed class StreamRelay(IDuplexPipe client, System.IO.Stream upstream, TimeSpan idleTimeout, StreamCounters counters)
{
    private const int ReadSize = 16 * 1024;

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        using var idle = new CancellationTokenSource();
        using var registration = cancellationToken.Register(static state => ((CancellationTokenSource)state!).Cancel(), idle);
        idle.CancelAfter(idleTimeout);
        var toUpstream = ClientToUpstreamAsync(idle);
        var toClient = UpstreamToClientAsync(idle);
        await Task.WhenAny(toUpstream, toClient);
        await idle.CancelAsync();
        await Task.WhenAll(Quietly(toUpstream), Quietly(toClient));
    }

    private async Task ClientToUpstreamAsync(CancellationTokenSource idle)
    {
        var cancellationToken = idle.Token;
        var input = client.Input;
        while (true)
        {
            var result = await input.ReadAsync(cancellationToken);
            var buffer = result.Buffer;
            foreach (var segment in buffer)
            {
                await upstream.WriteAsync(segment, cancellationToken);
                counters.ClientReceived += segment.Length;
                counters.UpstreamSent += segment.Length;
                idle.CancelAfter(idleTimeout);
            }

            input.AdvanceTo(buffer.End);
            if (result.IsCompleted || result.IsCanceled)
            {
                return;
            }
        }
    }

    private async Task UpstreamToClientAsync(CancellationTokenSource idle)
    {
        var cancellationToken = idle.Token;
        var output = client.Output;
        while (true)
        {
            var memory = output.GetMemory(ReadSize);
            var read = await upstream.ReadAsync(memory, cancellationToken);
            if (read == 0)
            {
                return;
            }

            output.Advance(read);
            counters.UpstreamReceived += read;
            var flushed = await output.FlushAsync(cancellationToken);
            counters.ClientSent += read;
            idle.CancelAfter(idleTimeout);
            if (flushed.IsCompleted)
            {
                return;
            }
        }
    }

    private static async Task Quietly(Task task)
    {
        try
        {
            await task;
        }
        catch (Exception exception) when (exception is IOException or OperationCanceledException or ObjectDisposedException or System.Net.Sockets.SocketException or InvalidOperationException)
        {
            return;
        }
    }
}
