using Microsoft.Extensions.Logging;

namespace WoodRun.Plugins.Observability.Zipkin;

internal sealed partial class ZipkinLog(ILogger logger)
{
    public void Warn(string message) => Warning(logger, message);

    public void BatchSize(int count) => Batch(logger, count);

    public void EnqueueFailed(string error) => Enqueue(logger, error);

    [LoggerMessage(EventId = 4101, Level = LogLevel.Warning, Message = "{Message}")]
    private static partial void Warning(ILogger logger, string message);

    [LoggerMessage(EventId = 4102, Level = LogLevel.Debug, Message = "zipkin batch size: {Count}")]
    private static partial void Batch(ILogger logger, int count);

    [LoggerMessage(EventId = 4103, Level = LogLevel.Error, Message = "failed to enqueue span: {Error}")]
    private static partial void Enqueue(ILogger logger, string error);
}
