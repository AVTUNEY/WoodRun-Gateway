using Microsoft.Extensions.Logging;
using WoodRun.Pdk.Plugins;
using WoodRun.Pdk.Tracing;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Observability.OpenTelemetry;

public sealed class OpenTelemetryDefinition : IPluginDefinition, IDisposable
{
    private readonly OtlpTransports _transports = new();

    public void Dispose() => _transports.Dispose();

    public string Name => OpenTelemetrySchema.Name;

    public int Priority => 14;

    public SchemaDefinition Schema => OpenTelemetrySchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities => [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var log = new PropagationLog(setup.Services.LoggerFactory.CreateLogger<OpenTelemetryDefinition>());
        var config = setup.ReadConfig(ObservabilityJsonContext.Default.OpenTelemetryConfig);
        var propagation = new OpenTelemetryPlugin(config, log);
        if (setup.Services.Tracing is null || config.TracesEndpoint is null)
        {
            return propagation;
        }

        var resource = new OtlpResource(config, setup.Services.NodeId, setup.Services.TemplatesEnabled);
        var sender = new OtlpExporter(config, _transports.Shared(config));
        return new OpenTelemetryExportPlugin(propagation, resource, setup.Services.Queues, setup.Instance.Id + ":traces", sender.SendAsync, log);
    }
}
