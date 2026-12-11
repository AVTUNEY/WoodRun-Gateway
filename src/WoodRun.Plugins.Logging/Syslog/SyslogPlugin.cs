using WoodRun.Pdk.Context;
using WoodRun.Pdk.Logging;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Plugins.Logging.Syslog;

internal sealed class SyslogPlugin(SyslogConfig config, SyslogWriter writer) : IPluginHandler, ILogPhase
{
    public void Log(PluginContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var severity = SyslogSeverity.ForStatus(context.Http.Response.StatusCode, config.SuccessfulSeverity, config.ClientErrorsSeverity, config.ServerErrorsSeverity);
        if (SyslogSeverity.Level(severity) > SyslogSeverity.Level(config.LogLevel))
        {
            return;
        }

        writer.Write(SyslogFacility.Priority(config.Facility, severity), LogEntryText.Encode(LogSerializer.Serialize(context)));
    }
}
