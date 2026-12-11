using Microsoft.Extensions.Logging;

namespace WoodRun.Plugins.Serverless.AzureFunctions;

internal static partial class AzureFunctionsLog
{
    [LoggerMessage(EventId = 7491, Level = LogLevel.Error, Message = "[azure-functions] {Error}")]
    public static partial void RequestFailed(ILogger logger, string error);
}
