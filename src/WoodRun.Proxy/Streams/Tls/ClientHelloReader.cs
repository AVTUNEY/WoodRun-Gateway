using System.IO.Pipelines;

namespace WoodRun.Proxy.Streams.Tls;

internal static class ClientHelloReader
{
    private const int MaxClientHelloBytes = 16 * 1024;

    public static async ValueTask<string?> PeekServerNameAsync(PipeReader input, CancellationToken cancellationToken)
    {
        while (true)
        {
            var result = await input.ReadAsync(cancellationToken);
            var buffer = result.Buffer;
            var status = ClientHelloParser.TryRead(buffer, out var serverName);
            if (status != ClientHelloStatus.Incomplete || result.IsCompleted || buffer.Length >= MaxClientHelloBytes)
            {
                input.AdvanceTo(buffer.Start);
                return status == ClientHelloStatus.Complete ? serverName : null;
            }

            input.AdvanceTo(buffer.Start, buffer.End);
        }
    }
}
