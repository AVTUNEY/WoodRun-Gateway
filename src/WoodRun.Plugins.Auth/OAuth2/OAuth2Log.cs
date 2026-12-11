using Microsoft.Extensions.Logging;

namespace WoodRun.Plugins.Auth.OAuth2;

internal static partial class OAuth2Log
{
    [LoggerMessage(EventId = 6101, Level = LogLevel.Warning, Message = "{Error}")]
    public static partial void RehashFailed(ILogger logger, string error);

    [LoggerMessage(EventId = 6102, Level = LogLevel.Error, Message = "anonymous consumer {Anonymous} is configured but doesn't exist")]
    public static partial void AnonymousMissing(ILogger logger, string anonymous);
}
