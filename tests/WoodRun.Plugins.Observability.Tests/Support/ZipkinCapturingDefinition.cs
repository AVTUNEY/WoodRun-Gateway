using WoodRun.Pdk.Plugins;
using WoodRun.Pdk.Queues;
using WoodRun.Plugins.Observability.Zipkin;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Observability.Tests.Support;

internal sealed class ZipkinCapturingDefinition(ZipkinLogCapture capture) : IPluginDefinition
{
    private readonly ZipkinDefinition _inner = new();
    private readonly QueueRegistry _queues = new(TimeProvider.System, capture);
    private readonly Microsoft.Extensions.Logging.ILoggerFactory _logging = capture.CreateFactory();

    public string Name => _inner.Name;

    public int Priority => _inner.Priority;

    public SchemaDefinition Schema => _inner.Schema;

    public IReadOnlyList<SchemaDefinition> Entities => _inner.Entities;

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var services = setup.Services with { LoggerFactory = _logging, Queues = _queues };
        return _inner.Create(new PluginSetup(setup.Instance, setup.Snapshot, services, new SharedPluginData()));
    }
}
