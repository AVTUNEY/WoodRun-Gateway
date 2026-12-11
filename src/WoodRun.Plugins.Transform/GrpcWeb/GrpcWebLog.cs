using Microsoft.Extensions.Logging;

namespace WoodRun.Plugins.Transform.GrpcWeb;

internal static partial class GrpcWebLog
{
    [LoggerMessage(EventId = 6411, Level = LogLevel.Error, Message = "{Error}")]
    public static partial void TranscodingFailed(ILogger logger, string error);

    [LoggerMessage(EventId = 6412, Level = LogLevel.Error, Message = "failed to decode upstream message: {Error}")]
    public static partial void DecodeFailed(ILogger logger, string error);
}
