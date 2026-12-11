using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Observability.Prometheus;

public sealed class PrometheusDefinition(PluginServices services) : IPluginDefinition, IConfigurablePlugin
{
    public PrometheusExporter Exporter { get; } = new(new PrometheusMetrics(), services);

    public string Name => PrometheusSchema.Name;

    public int Priority => 13;

    public SchemaDefinition Schema => PrometheusSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities => [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        return new PrometheusPlugin(setup.ReadConfig(ObservabilityJsonContext.Default.PrometheusConfig), Exporter.Metrics);
    }

    public void Configure(IReadOnlyList<IPluginHandler> handlers)
    {
        ArgumentNullException.ThrowIfNull(handlers);
        Exporter.IsEnabled = handlers.Count > 0;
        Exporter.ExportUpstreamHealth = handlers.OfType<PrometheusPlugin>().Any(static plugin => plugin.Config.UpstreamHealthMetrics);
    }
}
