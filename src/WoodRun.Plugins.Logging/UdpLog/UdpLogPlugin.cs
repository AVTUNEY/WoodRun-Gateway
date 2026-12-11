using System.Text;
using Microsoft.Extensions.Logging;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Logging;
using WoodRun.Pdk.Plugins;
using WoodRun.Pdk.Streams;

namespace WoodRun.Plugins.Logging.UdpLog;

internal sealed class UdpLogPlugin(UdpLogConfig config, DatagramSender sender, PluginServices services, ILogger logger) : IPluginHandler, ILogPhase, IStreamLogPhase
{
    public void Log(PluginContext context) => Send(LogEntryText.Encode(LogSerializer.Serialize(context)));

    public void Log(StreamContext context) => Send(LogEntryText.Encode(StreamLogSerializer.Serialize(context)));

    private void Send(string entry)
    {
        using var peer = services.ObserveSocketPeer(config.Host, config.Port, datagram: true);
        _ = sender.SendAsync(UdpLogSchema.Name, config.Host, config.Port, config.Timeout, Encoding.UTF8.GetBytes(entry), logger);
    }
}
