using Microsoft.Extensions.Logging;

namespace WoodRun.Llm.Filters;

internal static partial class AiLog
{
    [LoggerMessage(EventId = 7701, Level = LogLevel.Error, Message = "error running filter '{Name}': {Error}")]
    public static partial void FilterFailed(ILogger logger, string name, string error);

    [LoggerMessage(EventId = 7702, Level = LogLevel.Information, Message = "{Message}")]
    public static partial void BadRequest(ILogger logger, string message);

    [LoggerMessage(EventId = 7703, Level = LogLevel.Error, Message = "{Message}")]
    public static partial void Error(ILogger logger, string message);

    [LoggerMessage(EventId = 7704, Level = LogLevel.Warning, Message = "{Message}")]
    public static partial void Warning(ILogger logger, string message);

    [LoggerMessage(EventId = 7705, Level = LogLevel.Information, Message = "{Message}")]
    public static partial void Information(ILogger logger, string message);
}
