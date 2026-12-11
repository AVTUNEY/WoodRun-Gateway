using System.Globalization;
using WoodRun.Core.Lua;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Logging;
using WoodRun.Pdk.Plugins;
using WoodRun.Pdk.Queues;
using WoodRun.Pdk.Streams;

namespace WoodRun.Plugins.Logging.HttpLog;

internal sealed class HttpLogPlugin(HttpLogConfig config, QueueRegistry queues, HttpMessageInvoker client) : IPluginHandler, ILogPhase, IStreamLogPhase
{
    private readonly QueueSettings _queue = Settings(config);
    private readonly string _queueName = string.Join(':', config.HttpEndpoint, config.Method, config.ContentType,
        LuaNumberText.Format(config.Timeout), LuaNumberText.Format(config.Keepalive), config.RetryCount?.ToString(CultureInfo.InvariantCulture) ?? "nil");

    private readonly BatchHandler<string> _handler = new HttpLogSender(config with { Queue = Settings(config) }, client).SendAsync;

    public void Log(PluginContext context)
    {
        var entry = LogEntryText.Encode(LogSerializer.Serialize(context));
        queues.Enqueue(_queueName, _queue, _handler, entry);
    }

    public void Log(StreamContext context)
    {
        var entry = LogEntryText.Encode(StreamLogSerializer.Serialize(context));
        queues.Enqueue(_queueName, _queue, _handler, entry);
    }

    private static QueueSettings Settings(HttpLogConfig config)
    {
        var settings = config.Queue;
        if (config.QueueSize is { } size && size != 1)
        {
            settings = settings with { MaxBatchSize = size };
        }

        if (config.FlushTimeout is { } flush && flush != 2)
        {
            settings = settings with { MaxCoalescingDelay = flush };
        }

        return settings;
    }
}
