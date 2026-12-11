using Microsoft.Extensions.Logging;
using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Transform.GrpcGateway;

public sealed class GrpcGatewayDefinition : IPluginDefinition
{
    private const string SharedKeyPrefix = "grpc-gateway:";

    public string Name => GrpcGatewaySchema.Name;

    public int Priority => 998;

    public SchemaDefinition Schema => GrpcGatewaySchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities => [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var config = setup.ReadConfig(TransformJsonContext.Default.GrpcGatewayConfig);
        var endpoints = config.Proto is { } proto
            ? setup.Shared(SharedKeyPrefix + proto, _ => GrpcGatewayEndpoints.Load(proto))
            : null;
        return new GrpcGatewayPlugin(endpoints, setup.Services.LoggerFactory.CreateLogger(Name));
    }
}
