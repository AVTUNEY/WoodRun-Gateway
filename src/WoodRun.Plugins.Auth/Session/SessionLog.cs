using Microsoft.Extensions.Logging;

namespace WoodRun.Plugins.Auth.Session;

internal static partial class SessionLog
{
    [LoggerMessage(EventId = 6101, Level = LogLevel.Debug, Message = "session not present ({Reason})")]
    public static partial void NotPresent(ILogger logger, string? reason);

    [LoggerMessage(EventId = 6102, Level = LogLevel.Warning, Message = "session logout failed ({Reason})")]
    public static partial void LogoutFailed(ILogger logger, string? reason);

    [LoggerMessage(EventId = 6103, Level = LogLevel.Warning, Message = "session refresh failed ({Reason})")]
    public static partial void RefreshFailed(ILogger logger, string? reason);

    [LoggerMessage(EventId = 6104, Level = LogLevel.Error, Message = "session save failed ({Reason})")]
    public static partial void SaveFailed(ILogger logger, string? reason);

    [LoggerMessage(EventId = 6105, Level = LogLevel.Information, Message = "{Reason}")]
    public static partial void StorageNotice(ILogger logger, string reason);

    [LoggerMessage(EventId = 6106, Level = LogLevel.Warning, Message = "[session] {Reason}")]
    public static partial void RememberFailed(ILogger logger, string? reason);
}
