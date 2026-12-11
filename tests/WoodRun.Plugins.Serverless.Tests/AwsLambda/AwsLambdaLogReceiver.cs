using System.Threading.Channels;
using Microsoft.AspNetCore.Http;
using WoodRun.Plugins.Serverless.Tests.Support;

namespace WoodRun.Plugins.Serverless.Tests.AwsLambda;

internal sealed class AwsLambdaLogReceiver : IAsyncDisposable
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(10);

    private readonly Channel<string> _entries = Channel.CreateUnbounded<string>();
    private ServerlessKestrel? _server;

    public int Port => _server!.Port;

    public static async Task<AwsLambdaLogReceiver> StartAsync()
    {
        var receiver = new AwsLambdaLogReceiver();
        receiver._server = await ServerlessKestrel.StartAsync(receiver.ReceiveAsync, tls: false);
        return receiver;
    }

    public async Task<string> NextAsync()
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(_timeout);
        return await _entries.Reader.ReadAsync(timeout.Token);
    }

    public async ValueTask DisposeAsync()
    {
        if (_server is not null)
        {
            await _server.DisposeAsync();
        }
    }

    private async Task ReceiveAsync(HttpContext context)
    {
        using var reader = new StreamReader(context.Request.Body);
        await _entries.Writer.WriteAsync(await reader.ReadToEndAsync(context.RequestAborted), context.RequestAborted);
    }
}
