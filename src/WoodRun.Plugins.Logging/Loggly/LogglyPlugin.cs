using System.Text;
using Microsoft.Extensions.Logging;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Logging;
using WoodRun.Pdk.Plugins;
using WoodRun.Pdk.Streams;
using WoodRun.Plugins.Logging.Syslog;

namespace WoodRun.Plugins.Logging.Loggly;

internal sealed class LogglyPlugin(LogglyConfig config, PluginServices services, DatagramSender sender, ILogger logger) : IPluginHandler, ILogPhase, IStreamLogPhase
{
    private const int UserFacility = 8;

    public void Log(PluginContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var severity = SyslogSeverity.ForStatus(context.Http.Response.StatusCode, config.SuccessfulSeverity, config.ClientErrorsSeverity, config.ServerErrorsSeverity);
        Send(severity, LogEntryText.Encode(LogSerializer.Serialize(context)));
    }

    public void Log(StreamContext context) =>
        Send(config.SuccessfulSeverity, LogEntryText.Encode(StreamLogSerializer.Serialize(context)));

    private void Send(string severity, string json)
    {
        if (SyslogSeverity.Level(severity) > SyslogSeverity.Level(config.LogLevel))
        {
            return;
        }

        var message = LogglyMessage.Format(config, UserFacility + SyslogSeverity.Level(severity), services.TimeProvider.GetUtcNow(), services.Hostname, json);
        using var peer = services.ObserveSocketPeer(config.Host, config.Port, datagram: true);
        _ = sender.SendAsync(LogglySchema.Name, config.Host, config.Port, config.Timeout, Encoding.UTF8.GetBytes(message), logger);
    }
}
