using WoodRun.Declarative.Loading;
using static WoodRun.Declarative.Tests.Flatten.ExpectedEntities;

namespace WoodRun.Declarative.Tests.Flatten;

public sealed class FlattenPluginsInRoutesInServicesTests
{
    private const string LinkedRoute = """{"service":{"id":"UUID"}""";

    private readonly DeclarativeConfigLoader _loader = DeclarativeTestKit.CreateLoader();

    [Fact(DisplayName = "accepts an empty list")]
    public void Accepts_an_empty_list()
    {
        var result = _loader.Flatten(DeclarativeTestKit.Yaml("""
            _format_version: "1.1"
            services:
            - name: foo
              host: example.com
              protocol: https
              routes:
              - name: foo
                path_handling: v0
                methods: ["GET"]
                plugins:
            """));

        Idempotent.Same(Entities(
            ("routes", [RouteWith(LinkedRoute + ""","name":"foo","methods":["GET"]}""")]),
            ("services", [ServiceWith("""{"name":"foo","host":"example.com","protocol":"https"}""")])), result.Entities);
    }

    [Fact(DisplayName = "accepts entities", Skip = SkipReasons.PluginSchemas)]
    public void Accepts_entities()
    {
    }
}
