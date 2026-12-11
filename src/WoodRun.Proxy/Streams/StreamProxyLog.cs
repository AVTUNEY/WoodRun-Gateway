using Microsoft.Extensions.Logging;

namespace WoodRun.Proxy.Streams;

internal static partial class StreamProxyLog
{
    [LoggerMessage(Level = LogLevel.Error, Message = "no Route found with those values")]
    public static partial void NoRoute(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "no Service found with those values")]
    public static partial void NoService(ILogger logger);

    [LoggerMessage(Level = LogLevel.Error, Message = "failed to connect to upstream {Endpoint}")]
    public static partial void ConnectFailed(ILogger logger, string endpoint, Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "failed to find upstream peer: {Error}")]
    public static partial void NoPeer(ILogger logger, string error);

    [LoggerMessage(Level = LogLevel.Error, Message = "unexpected protocols in matched Route")]
    public static partial void UnexpectedProtocols(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "stream TLS handshake failed")]
    public static partial void HandshakeFailed(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "stream plugin {Plugin} failed")]
    public static partial void PluginFailed(ILogger logger, string plugin, Exception exception);
}
