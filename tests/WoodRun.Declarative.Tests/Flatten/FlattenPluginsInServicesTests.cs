using WoodRun.Declarative.Loading;
using static WoodRun.Declarative.Tests.Flatten.ExpectedEntities;

namespace WoodRun.Declarative.Tests.Flatten;

public sealed class FlattenPluginsInServicesTests
{
    private readonly DeclarativeConfigLoader _loader = DeclarativeTestKit.CreateLoader();

    [Fact(DisplayName = "accepts an empty list")]
    public void Accepts_an_empty_list()
    {
        var result = _loader.Flatten(DeclarativeTestKit.Yaml("""
            _format_version: "1.1"
            services:
            - name: foo
              plugins: []
              host: example.com
            """));

        Idempotent.Same(Entities(("services", [ServiceWith("""{"name":"foo","host":"example.com"}""")])), result.Entities);
    }

    [Fact(DisplayName = "accepts entities", Skip = SkipReasons.PluginSchemas)]
    public void Accepts_entities()
    {
    }
}
