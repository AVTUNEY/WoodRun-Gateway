using Microsoft.Extensions.Logging;

namespace WoodRun.Pdk.Tracing;

public sealed partial class PropagationLog(ILogger logger)
{
    public Action<string> Warn { get; } = message => Warning(logger, message);

    public Action<string> Error { get; } = message => Failure(logger, message);

    [LoggerMessage(EventId = 4001, Level = LogLevel.Warning, Message = "{Message}")]
    private static partial void Warning(ILogger logger, string message);

    [LoggerMessage(EventId = 4002, Level = LogLevel.Error, Message = "{Message}")]
    private static partial void Failure(ILogger logger, string message);
}
