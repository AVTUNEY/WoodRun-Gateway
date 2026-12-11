using System.IO.Pipelines;
using System.Net.Security;

namespace WoodRun.Proxy.Streams.Tls;

internal sealed record StreamTlsAcceptance(IDuplexPipe? Client, bool Logged, SslStream? Tls = null, StreamPipe? Pipe = null)
{
    public static StreamTlsAcceptance Plain(IDuplexPipe client) => new(client, Logged: true);

    public static StreamTlsAcceptance Ended { get; } = new(null, Logged: false);

    public async ValueTask CloseAsync()
    {
        if (Pipe is not null)
        {
            await Pipe.Input.CompleteAsync();
            await Pipe.Output.CompleteAsync();
        }

        if (Tls is not null)
        {
            await Tls.DisposeAsync();
        }
    }
}
