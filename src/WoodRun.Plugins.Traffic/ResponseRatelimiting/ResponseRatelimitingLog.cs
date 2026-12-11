using Microsoft.Extensions.Logging;

namespace WoodRun.Plugins.Traffic.ResponseRatelimiting;

internal static partial class ResponseRatelimitingLog
{
    [LoggerMessage(EventId = 7101, Level = LogLevel.Error, Message = "failed to get usage: {Error}")]
    public static partial void UsageFailed(ILogger logger, string error);

    [LoggerMessage(EventId = 7102, Level = LogLevel.Error, Message = "{Policy} policy: could not increment counter: {Error}")]
    public static partial void IncrementFailed(ILogger logger, string policy, string error);
}
