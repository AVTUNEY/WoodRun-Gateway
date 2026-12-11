using Microsoft.Extensions.Logging;

namespace WoodRun.Plugins.Transform.GrpcGateway;

internal static partial class GrpcGatewayLog
{
    [LoggerMessage(EventId = 6401, Level = LogLevel.Error, Message = "{Error}")]
    public static partial void TranscodingFailed(ILogger logger, string error);

    [LoggerMessage(EventId = 6402, Level = LogLevel.Warning, Message = "Unable to map grpc-status {GrpcStatus} to HTTP status code")]
    public static partial void UnmappedStatus(ILogger logger, string grpcStatus);

    [LoggerMessage(EventId = 6403, Level = LogLevel.Error, Message = "failed to decode upstream message: {Error}")]
    public static partial void DecodeFailed(ILogger logger, string error);
}
