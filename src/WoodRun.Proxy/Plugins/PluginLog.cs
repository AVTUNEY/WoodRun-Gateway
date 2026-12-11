using Microsoft.Extensions.Logging;

namespace WoodRun.Proxy.Plugins;

internal static partial class PluginLog
{
    [LoggerMessage(EventId = 2001, Level = LogLevel.Error, Message = "failed to run plugin '{Plugin}' in phase {Phase}")]
    public static partial void PhaseFailed(ILogger logger, string plugin, string phase, Exception exception);
}
