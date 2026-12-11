using Microsoft.Extensions.Logging;

namespace WoodRun.Plugins.Ai;

internal static partial class AiPluginLog
{
    [LoggerMessage(EventId = 7720, Level = LogLevel.Error, Message = "error authenticating with {Provider} using native provider auth, {Error}")]
    public static partial void IdentityFailed(ILogger logger, string provider, string error);

    [LoggerMessage(EventId = 7721, Level = LogLevel.Error, Message = "{Message}")]
    public static partial void Error(ILogger logger, string message);

    [LoggerMessage(EventId = 7722, Level = LogLevel.Debug, Message = "{Message}")]
    public static partial void Debug(ILogger logger, string message);

    [LoggerMessage(EventId = 7723, Level = LogLevel.Error, Message = "bad regex pattern '{Pattern}', failed to execute: {Error}")]
    public static partial void BadPattern(ILogger logger, string pattern, string error);
}
