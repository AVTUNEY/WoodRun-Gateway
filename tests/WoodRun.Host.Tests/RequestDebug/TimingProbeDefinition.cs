using WoodRun.Host.Tests.Plugins;
using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Host.Tests.RequestDebug;

internal sealed class TimingProbeDefinition(Uri address, int redisPort, SocketProbe sockets) : IPluginDefinition
{
    public const string PluginName = "timing-probe";

    public string Name => PluginName;

    public int Priority => 40;

    public SchemaDefinition Schema { get; } = TestPluginSchemas.Create(PluginName);

    public IReadOnlyList<SchemaDefinition> Entities { get; } = [];

    public IPluginHandler Create(PluginSetup setup) => new TimingProbe(setup.Services, address, redisPort, sockets);
}
