using System.Threading.Channels;
using Microsoft.Extensions.Logging;

namespace WoodRun.Pdk.Queues;

internal sealed class BatchQueue<T>
{
    private readonly string _name;
    private readonly QueueSettings _settings;
    private readonly TimeProvider _time;
    private readonly ILogger _logger;
    private readonly Channel<T> _channel;
    private BatchHandler<T> _handler;
    private long _bytes;

    public BatchQueue(string name, QueueSettings settings, BatchHandler<T> handler, TimeProvider time, ILogger logger)
    {
        (_name, _settings, _handler, _time, _logger) = (name, settings, handler, time, logger);
        _channel = Channel.CreateBounded<T>(new BoundedChannelOptions(settings.MaxEntries)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
        }, dropped => Dropped(dropped));
        if (settings.ConcurrencyLimit == 1)
        {
            _ = ConsumeAsync();
        }
    }

    public string? Enqueue(T entry, BatchHandler<T> handler)
    {
        _handler = handler;
        if (_settings.ConcurrencyLimit != 1)
        {
            _ = HandleAsync([entry]);
            return null;
        }

        if (_settings.MaxBytes is { } maxBytes && entry is string text)
        {
            if (text.Length > maxBytes)
            {
                return $"string to be queued is longer ({text.Length} bytes) than the queue's max_bytes ({maxBytes} bytes)";
            }

            while (Interlocked.Read(ref _bytes) + text.Length > maxBytes && _channel.Reader.TryRead(out var oldest))
            {
                Account(oldest, -1);
            }

            Account(entry, 1);
        }

        _channel.Writer.TryWrite(entry);
        return null;
    }

    private async Task ConsumeAsync()
    {
        var reader = _channel.Reader;
        while (await reader.WaitToReadAsync())
        {
            var batch = new List<T>(_settings.MaxBatchSize);
            var started = _time.GetTimestamp();
            while (batch.Count < _settings.MaxBatchSize)
            {
                if (reader.TryRead(out var entry))
                {
                    Account(entry, -1);
                    batch.Add(entry);
                    continue;
                }

                var remaining = TimeSpan.FromSeconds(_settings.MaxCoalescingDelay) - _time.GetElapsedTime(started);
                if (batch.Count == 0 || remaining <= TimeSpan.Zero || !await WaitAsync(reader, remaining))
                {
                    break;
                }
            }

            if (batch.Count > 0)
            {
                await HandleAsync(batch);
            }
        }
    }

    private async Task<bool> WaitAsync(ChannelReader<T> reader, TimeSpan timeout)
    {
        using var cancellation = new CancellationTokenSource(timeout, _time);
        try
        {
            return await reader.WaitToReadAsync(cancellation.Token);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    private async Task HandleAsync(List<T> batch)
    {
        var started = _time.GetTimestamp();
        for (var attempt = 0; ; attempt++)
        {
            var error = await TryHandleAsync(batch);
            if (error is null)
            {
                return;
            }

            QueueLog.HandlerFailed(_logger, _name, error);
            if (_time.GetElapsedTime(started).TotalSeconds > _settings.MaxRetryTime)
            {
                QueueLog.EntriesLost(_logger, _name, batch.Count);
                return;
            }

            await Task.Delay(TimeSpan.FromSeconds(Math.Min(_settings.MaxRetryDelay, Math.Pow(2, attempt) * _settings.InitialRetryDelay)), _time);
        }
    }

    private async Task<string?> TryHandleAsync(List<T> batch)
    {
        try
        {
            return await _handler(batch, CancellationToken.None);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return exception.Message;
        }
    }

    private void Dropped(T entry)
    {
        Account(entry, -1);
        QueueLog.Dropping(_logger, _name);
    }

    private void Account(T entry, int sign)
    {
        if (_settings.MaxBytes is not null && entry is string text)
        {
            Interlocked.Add(ref _bytes, sign * text.Length);
        }
    }
}
