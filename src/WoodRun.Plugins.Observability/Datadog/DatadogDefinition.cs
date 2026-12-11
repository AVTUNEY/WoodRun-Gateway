using Microsoft.Extensions.Logging;
using WoodRun.Pdk.Plugins;
using WoodRun.Pdk.Queues;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Observability.Datadog;

public sealed class DatadogDefinition : IPluginDefinition
{
    private const string QueueTarget = "Datadog";

    private readonly MetricDatagramSockets _sockets = new();
    private readonly DatadogAgent _agent;

    public DatadogDefinition()
        : this(DatadogAgent.FromEnvironment())
    {
    }

    internal DatadogDefinition(DatadogAgent agent) => _agent = agent;

    public string Name => DatadogSchema.Name;

    public int Priority => 10;

    public SchemaDefinition Schema => DatadogSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities => [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var config = setup.ReadConfig(ObservabilityJsonContext.Default.DatadogConfig);
        var services = setup.Services;
        var logger = services.LoggerFactory.CreateLogger(Name);
        BatchHandler<MetricsLogEntry> handler = new DatadogBatchSender(config, _agent, _sockets, services, logger).SendAsync;
        var settings = LegacyQueueSettings.Apply(config.Queue, config.QueueSize, config.FlushTimeout);
        return new DatadogPlugin(new MetricsQueue(services.Queues, setup.Instance.Id, settings, handler, QueueTarget, logger));
    }
}
