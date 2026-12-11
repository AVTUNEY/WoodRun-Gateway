using System.Threading.Channels;
using WoodRun.Data.Postgres.Dao;

namespace WoodRun.Data.Postgres.Sync;

internal static class ChangeReader
{
    public static async Task<List<EntityChange>> ReadAsync(ChannelReader<EntityChange> reader, TimeSpan wait, TimeSpan debounce, TimeProvider time, CancellationToken cancellationToken)
    {
        var changes = new List<EntityChange>();
        if (!await WaitAsync(reader, wait, time, cancellationToken))
        {
            return changes;
        }

        await Task.Delay(debounce, time, cancellationToken);
        while (reader.TryRead(out var change))
        {
            changes.Add(change);
        }

        return changes;
    }

    private static async Task<bool> WaitAsync(ChannelReader<EntityChange> reader, TimeSpan wait, TimeProvider time, CancellationToken cancellationToken)
    {
        if (wait <= TimeSpan.Zero)
        {
            return reader.TryPeek(out _);
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(wait);
        try
        {
            return await reader.WaitToReadAsync(timeout.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return false;
        }
    }
}
