using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace WoodRun.Plugins.Observability.Tests.Support;

internal sealed class ZipkinLogCapture : ILoggerProvider, ILogger
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan _poll = TimeSpan.FromMilliseconds(50);

    private readonly ConcurrentQueue<string> _lines = new();

    public ILoggerFactory CreateFactory() =>
        LoggerFactory.Create(builder => builder.AddProvider(this).SetMinimumLevel(LogLevel.Debug));

    public ILogger CreateLogger(string categoryName) => this;

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
        _lines.Enqueue(formatter(state, exception));

    public void Clear() => _lines.Clear();

    public async Task<bool> HasLineAsync(string fragment)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(_timeout);
        while (!timeout.IsCancellationRequested)
        {
            if (_lines.Any(line => line.Contains(fragment, StringComparison.Ordinal)))
            {
                return true;
            }

            await Task.Delay(_poll, CancellationToken.None);
        }

        return false;
    }

    public void Dispose()
    {
    }
}
