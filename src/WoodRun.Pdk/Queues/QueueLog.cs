using Microsoft.Extensions.Logging;

namespace WoodRun.Pdk.Queues;

internal static partial class QueueLog
{
    [LoggerMessage(EventId = 3001, Level = LogLevel.Warning, Message = "queue {Queue}: handler could not process entries: {Error}")]
    public static partial void HandlerFailed(ILogger logger, string queue, string error);

    [LoggerMessage(EventId = 3002, Level = LogLevel.Error, Message = "queue {Queue}: could not send entries due to max_retry_time exceeded. {Count} queue entries were lost")]
    public static partial void EntriesLost(ILogger logger, string queue, int count);

    [LoggerMessage(EventId = 3003, Level = LogLevel.Error, Message = "queue {Queue}: queue full, dropping old entries until processing is successful again")]
    public static partial void Dropping(ILogger logger, string queue);
}
