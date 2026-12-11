using WoodRun.Core.Snapshots;
using WoodRun.Declarative.Loading;
using WoodRun.Declarative.Snapshots;
using WoodRun.Host.Hosting;
using WoodRun.Schema.Entities;

namespace WoodRun.Plugins.Traffic.Tests.Acme;

internal static class AcmeSnapshots
{
    public static ConfigSnapshot Build(string declarativeConfig)
    {
        var loader = new DeclarativeConfigLoader(new DeclarativeLoaderOptions { Schemas = new EntitySchemaOptions { Plugins = GatewayPlugins.Bundled.Schemas } });
        var parsed = loader.ParseString(declarativeConfig);
        Assert.True(parsed.IsValid, parsed.ErrorText);
        return ConfigSnapshotBuilder.Build(parsed.Configuration!, loader.Entities);
    }
}
