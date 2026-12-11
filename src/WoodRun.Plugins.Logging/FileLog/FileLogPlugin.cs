using WoodRun.Pdk.Context;
using WoodRun.Pdk.Logging;
using WoodRun.Pdk.Plugins;
using WoodRun.Pdk.Streams;

namespace WoodRun.Plugins.Logging.FileLog;

internal sealed class FileLogPlugin(FileLogConfig config, FileLogWriter writer) : IPluginHandler, ILogPhase, IStreamLogPhase
{
    public void Log(PluginContext context) =>
        writer.Write(LogEntryText.Encode(LogSerializer.Serialize(context)) + "\n", config.Reopen);

    public void Log(StreamContext context) =>
        writer.Write(LogEntryText.Encode(StreamLogSerializer.Serialize(context)) + "\n", config.Reopen);
}
