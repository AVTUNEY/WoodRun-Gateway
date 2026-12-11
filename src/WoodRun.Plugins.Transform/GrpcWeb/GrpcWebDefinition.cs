using Microsoft.Extensions.Logging;
using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Transform.GrpcWeb;

public sealed class GrpcWebDefinition : IPluginDefinition
{
    private const string SharedKeyPrefix = "grpc-web:";

    public string Name => GrpcWebSchema.Name;

    public int Priority => 3;

    public SchemaDefinition Schema => GrpcWebSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities => [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var config = setup.ReadConfig(TransformJsonContext.Default.GrpcWebConfig);
        var methods = config.Proto is { } proto
            ? setup.Shared(SharedKeyPrefix + proto, _ => GrpcWebMethods.Load(proto))
            : null;
        return new GrpcWebPlugin(config, methods, setup.Services.LoggerFactory.CreateLogger(Name));
    }
}
