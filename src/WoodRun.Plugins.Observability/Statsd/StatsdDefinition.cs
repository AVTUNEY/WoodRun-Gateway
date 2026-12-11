using Microsoft.Extensions.Logging;
using WoodRun.Pdk.Plugins;
using WoodRun.Pdk.Queues;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Observability.Statsd;

public sealed class StatsdDefinition : IPluginDefinition
{
    private const string NodeSegment = ".node.";
    private const string QueueTarget = "StatsD server";

    private readonly MetricDatagramSockets _sockets = new();

    public string Name => StatsdSchema.Name;

    public int Priority => 11;

    public SchemaDefinition Schema => StatsdSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities => [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var config = setup.ReadConfig(ObservabilityJsonContext.Default.StatsdConfig);
        var services = setup.Services;
        var hostname = services.Hostname.Replace('.', '_');
        var filter = new StatsdStatusFilter(config.AllowStatusCodes);
        if (Prefix(config, hostname) is not { } prefix)
        {
            return new StatsdPlugin(filter, null);
        }

        var logger = services.LoggerFactory.CreateLogger(Name);
        BatchHandler<MetricsLogEntry> handler = new StatsdBatchSender(config, prefix, hostname, _sockets, services, logger).SendAsync;
        var settings = LegacyQueueSettings.Apply(config.Queue, config.QueueSize, config.FlushTimeout);
        return new StatsdPlugin(filter, new MetricsQueue(services.Queues, setup.Instance.Id, settings, handler, QueueTarget, logger));
    }

    private static string? Prefix(StatsdConfig config, string hostname)
    {
        if (!config.HostnameInPrefix || config.TagStyle is not null)
        {
            return config.Prefix ?? StatsdSchema.DefaultPrefix;
        }

        return config.Prefix is null ? null : config.Prefix + NodeSegment + hostname;
    }
}
