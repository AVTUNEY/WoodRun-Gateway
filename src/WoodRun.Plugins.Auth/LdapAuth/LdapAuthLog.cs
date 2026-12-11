using Microsoft.Extensions.Logging;

namespace WoodRun.Plugins.Auth.LdapAuth;

internal static partial class LdapAuthLog
{
    [LoggerMessage(EventId = 6101, Level = LogLevel.Error, Message = "failed to connect to {Host}:{Port}: {Error}")]
    public static partial void ConnectFailed(ILogger logger, string host, int port, string error);

    [LoggerMessage(EventId = 6102, Level = LogLevel.Error, Message = "{Error}")]
    public static partial void AuthenticationFailed(ILogger logger, string error);

    [LoggerMessage(EventId = 6104, Level = LogLevel.Information, Message = "header_type: {HeaderType} not found in authorization header value")]
    public static partial void HeaderTypeNotFound(ILogger logger, string headerType);

    [LoggerMessage(EventId = 6105, Level = LogLevel.Error, Message = "error while find header_type: {HeaderType} in authorization header value")]
    public static partial void HeaderTypeInvalid(ILogger logger, string headerType);

    [LoggerMessage(EventId = 6106, Level = LogLevel.Error, Message = "no valid credentials found in authorization header value")]
    public static partial void CredentialsNotFound(ILogger logger);
}
