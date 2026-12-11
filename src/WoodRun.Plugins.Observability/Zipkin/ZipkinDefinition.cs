using Microsoft.Extensions.Logging;
using WoodRun.Pdk.Plugins;
using WoodRun.Pdk.Tracing;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Observability.Zipkin;

public sealed class ZipkinDefinition : IPluginDefinition
{
    private const string StreamStatePrefix = "zipkin:";

    public string Name => ZipkinSchema.Name;

    public int Priority => 100000;

    public SchemaDefinition Schema => ZipkinSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities => [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var services = setup.Services;
        var config = setup.ReadConfig(ObservabilityJsonContext.Default.ZipkinConfig);
        var logger = services.LoggerFactory.CreateLogger<ZipkinDefinition>();
        var log = new ZipkinLog(logger);
        var sender = new ZipkinSender(config, ZipkinConnector.Client(config), log);
        var reporter = new ZipkinReporter(services.Queues, setup.Instance.Id, config.Queue, sender.SendAsync, log);
        var runtime = new ZipkinRuntime(
            new PropagationLog(logger),
            new ZipkinRequestSpans(config, log),
            new ZipkinSpanFinisher(config, reporter, services.NodeId),
            services.TimeProvider,
            string.Concat(StreamStatePrefix, setup.Instance.Id));
        return new ZipkinPlugin(config, runtime);
    }
}
