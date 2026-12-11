using Microsoft.Extensions.Logging;
using Yarp.ReverseProxy.Forwarder;

namespace WoodRun.Proxy.Pipeline;

internal static partial class ProxyLog
{
    [LoggerMessage(Level = LogLevel.Error, Message = "upstream request failed ({Error}) for {Host}")]
    public static partial void UpstreamFailed(ILogger logger, ForwarderError error, string host, Exception? exception);
}
