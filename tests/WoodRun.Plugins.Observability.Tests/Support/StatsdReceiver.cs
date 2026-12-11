using System.Threading.Channels;

namespace WoodRun.Plugins.Observability.Tests.Support;

internal static class StatsdReceiver
{
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
    public static readonly TimeSpan Quiet = TimeSpan.FromSeconds(1);

    public static async Task<string> NextAsync(ChannelReader<string> reader)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(Timeout);
        return await reader.ReadAsync(timeout.Token);
    }

    public static async Task<bool> NothingArrivesAsync(ChannelReader<string> reader)
    {
        using var quiet = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        quiet.CancelAfter(Quiet);
        try
        {
            await reader.WaitToReadAsync(quiet.Token);
            return false;
        }
        catch (OperationCanceledException) when (!TestContext.Current.CancellationToken.IsCancellationRequested)
        {
            return true;
        }
    }
}
