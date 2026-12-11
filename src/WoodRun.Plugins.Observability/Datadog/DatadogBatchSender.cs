using Microsoft.Extensions.Logging;

namespace WoodRun.Plugins.Observability.Datadog;

internal sealed class DatadogBatchSender(DatadogConfig config, DatadogAgent agent, MetricDatagramSockets sockets, Pdk.Plugins.PluginServices services, ILogger logger)
{
    private const string UdpConnect = "setpeername";
    private const string MissingLatencies = "attempt to index field 'latencies' (a nil value)";

    private readonly IReadOnlyList<DatadogMetricConfig> _metrics = config.Metrics ?? [];
    private readonly string _prefix = config.Prefix ?? DatadogSchema.DefaultPrefix;

    public ValueTask<string?> SendAsync(IReadOnlyList<MetricsLogEntry> entries, CancellationToken cancellationToken)
    {
        var host = config.Host ?? agent.Host;
        var port = config.Port ?? agent.Port;
        if (PeerArguments.Check(UdpConnect, host, port) is { } argumentError)
        {
            return ValueTask.FromResult<string?>(argumentError);
        }

        using var peer = services.ObserveSocketPeer(host!, port!.Value, datagram: true);
        if (!sockets.TryConnect(host!, port!.Value, out var socket, out var connectError))
        {
            return ValueTask.FromResult<string?>(PeerArguments.ConnectFailed(host, port, connectError));
        }

        var (messages, error) = Collect(entries);
        foreach (var message in messages)
        {
            sockets.Send(socket, host!, port.Value, message, DatadogSchema.Name, logger);
        }

        return ValueTask.FromResult(error);
    }

    private (List<string> Messages, string? Error) Collect(IReadOnlyList<MetricsLogEntry> entries)
    {
        var messages = new List<string>();
        foreach (var entry in entries)
        {
            if (!entry.HasLatencies)
            {
                return (messages, MissingLatencies);
            }

            foreach (var metric in _metrics)
            {
                if (Message(entry, metric) is { } message)
                {
                    messages.Add(message);
                }
            }
        }

        return (messages, null);
    }

    private string? Message(MetricsLogEntry entry, DatadogMetricConfig metric)
    {
        if (LogStatistics.StatName(metric.Name) is not { } stat)
        {
            return null;
        }

        var consumerId = DatadogConsumer.Id(metric.ConsumerIdentifier, entry.Consumer);
        var tags = DatadogTags.Compose(config, entry, consumerId, metric.Tags);
        var value = LuaValueText.Format(LogStatistics.Value(metric.Name, entry));
        return DatadogMessage.Create(_prefix, stat, value, StatTypes.Suffix(metric.StatType), metric.SampleRate, tags);
    }
}
