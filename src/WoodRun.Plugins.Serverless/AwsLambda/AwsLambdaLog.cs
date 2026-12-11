using Microsoft.Extensions.Logging;

namespace WoodRun.Plugins.Serverless.AwsLambda;

internal static partial class AwsLambdaLog
{
    [LoggerMessage(EventId = 7501, Level = LogLevel.Error, Message = "[aws-lambda] request body was buffered to disk, too large")]
    public static partial void BodyBufferedToDisk(ILogger logger);

    [LoggerMessage(EventId = 7502, Level = LogLevel.Error, Message = "[aws-lambda] {Error}")]
    public static partial void ProxyResponseInvalid(ILogger logger, string error);
}
