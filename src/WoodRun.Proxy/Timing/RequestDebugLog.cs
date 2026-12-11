using Microsoft.Extensions.Logging;

namespace WoodRun.Proxy.Timing;

internal static partial class RequestDebugLog
{
    [LoggerMessage(EventId = 3201, Level = LogLevel.Information, SkipEnabledCheck = true, Message = "[request-debug] request_id: {RequestId} output: {Output}")]
    public static partial void Output(ILogger logger, string requestId, string output);

    [LoggerMessage(EventId = 3202, Level = LogLevel.Information, SkipEnabledCheck = true, Message = "[request-debug] request_id: {RequestId} parts: {Number}/{Parts} output: {Output}")]
    public static partial void Part(ILogger logger, string requestId, int number, int parts, string output);
}
