using WoodRun.Pdk.Context;
using WoodRun.Pdk.Logging;
using WoodRun.Pdk.Plugins;
using WoodRun.Pdk.Streams;

namespace WoodRun.Plugins.Logging.TcpLog;

internal sealed class TcpLogPlugin(TcpLogWriter writer) : IPluginHandler, ILogPhase, IStreamLogPhase
{
    public void Log(PluginContext context) => writer.Enqueue(LogEntryText.Encode(LogSerializer.Serialize(context)));

    public void Log(StreamContext context) => writer.Enqueue(LogEntryText.Encode(StreamLogSerializer.Serialize(context)));
}
