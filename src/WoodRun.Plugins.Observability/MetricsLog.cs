using Microsoft.Extensions.Logging;

namespace WoodRun.Plugins.Observability;

internal static partial class MetricsLog
{
    [LoggerMessage(EventId = 5101, Level = LogLevel.Error, Message = "[{Plugin}] failed to send data to {Host}:{Port}: {Error}")]
    public static partial void SendFailed(ILogger logger, string plugin, string host, int port, string error);

    [LoggerMessage(EventId = 5102, Level = LogLevel.Error, Message = "failed to enqueue log entry to {Target}: {Error}")]
    public static partial void EnqueueFailed(ILogger logger, string target, string error);

    [LoggerMessage(EventId = 5103, Level = LogLevel.Warning, Message = "[statsd] configured udp_packet_size is smaller than single message of length {Length}, UDP packet may be truncated")]
    public static partial void PacketSizeTooSmall(ILogger logger, int length);
}
