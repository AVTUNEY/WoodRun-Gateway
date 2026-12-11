using Microsoft.Extensions.Logging;

namespace WoodRun.Host.Hosting;

internal static partial class HostLog
{
    [LoggerMessage(EventId = 3003, Level = LogLevel.Information, Message = "Request debug token file written to {Path}")]
    public static partial void TokenFileWritten(ILogger logger, string path);

    [LoggerMessage(EventId = 3002, Level = LogLevel.Error, Message = "Failed to write request debug token file {Path}")]
    public static partial void TokenFileFailed(ILogger logger, string path, Exception exception);

    [LoggerMessage(EventId = 3001, Level = LogLevel.Error, Message = "{Message}")]
    public static partial void DatabaseSyncFailed(ILogger logger, string message);
}
