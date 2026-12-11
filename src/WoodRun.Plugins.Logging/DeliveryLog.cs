using Microsoft.Extensions.Logging;

namespace WoodRun.Plugins.Logging;

internal static partial class DeliveryLog
{
    [LoggerMessage(Level = LogLevel.Error, Message = "[{Plugin}] failed to send data to {Host}:{Port}: {Error}")]
    public static partial void SendFailed(ILogger logger, string plugin, string host, int port, string error);
}
