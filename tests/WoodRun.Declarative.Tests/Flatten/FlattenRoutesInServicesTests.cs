using WoodRun.Declarative.Loading;
using static WoodRun.Declarative.Tests.Flatten.ExpectedEntities;

namespace WoodRun.Declarative.Tests.Flatten;

public sealed class FlattenRoutesInServicesTests
{
    private const string LinkedRoute = """{"service":{"id":"UUID"}""";

    private const string MultipleRoutes = """
        _format_version: "1.1"
        services:
        - name: foo
          host: example.com
          protocol: https
          routes:
            - path_handling: v0
              paths:
              - /path
              name: r1
            - path_handling: v0
              hosts:
              - example.com
              name: r2
            - path_handling: v0
              methods: ["GET", "POST"]
              name: r3
        - name: bar
          host: example.test
          port: 3000
          routes:
            - path_handling: v0
              paths:
              - /path
              hosts:
              - example.com
              methods: ["GET", "POST"]
              name: r4
        """;

    private readonly DeclarativeConfigLoader _loader = DeclarativeTestKit.CreateLoader();

    [Fact(DisplayName = "accepts an empty list")]
    public void Accepts_an_empty_list()
    {
        var result = _loader.Flatten(DeclarativeTestKit.Yaml("""
            _format_version: "1.1"
            services:
            - name: foo
              routes: []
              host: example.com
            """));

        Idempotent.Same(Entities(("services", [ServiceWith("""{"name":"foo","host":"example.com"}""")])), result.Entities);
    }

    [Fact(DisplayName = "accepts a single entity")]
    public void Accepts_a_single_entity()
    {
        var result = _loader.Flatten(DeclarativeTestKit.Yaml("""
            _format_version: "1.1"
            services:
            - name: foo
              host: example.com
              protocol: https
              routes:
                - path_handling: v0
                  paths:
                  - /path
            """));

        Idempotent.Same(Entities(
            ("routes", [RouteWith(LinkedRoute + ""","paths":["/path"]}""")]),
            ("services", [ServiceWith("""{"name":"foo","host":"example.com","protocol":"https"}""")])), result.Entities);
    }

    [Fact(DisplayName = "accepts multiple entities")]
    public void Accepts_multiple_entities()
    {
        var result = _loader.Flatten(DeclarativeTestKit.Yaml(MultipleRoutes));

        Idempotent.Same(Entities(
            ("routes",
            [
                RouteWith(LinkedRoute + ""","name":"r1","paths":["/path"]}"""),
                RouteWith(LinkedRoute + ""","name":"r2","hosts":["example.com"]}"""),
                RouteWith(LinkedRoute + ""","name":"r3","methods":["GET","POST"]}"""),
                RouteWith(LinkedRoute + ""","name":"r4","paths":["/path"],"hosts":["example.com"],"methods":["GET","POST"]}"""),
            ]),
            ("services",
            [
                ServiceWith("""{"name":"bar","host":"example.test","port":3000}"""),
                ServiceWith("""{"name":"foo","host":"example.com","protocol":"https"}"""),
            ])), result.Entities);
    }
}
