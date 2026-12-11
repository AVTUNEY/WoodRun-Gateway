using WoodRun.Declarative.Loading;
using static WoodRun.Declarative.Tests.ProcessAutoFields.SelectProcessing;

namespace WoodRun.Declarative.Tests.ProcessAutoFields;

public sealed class ProcessAutoFieldsRoutesInServicesTests
{
    private readonly DeclarativeConfigLoader _loader = DeclarativeTestKit.CreateLoader();

    [Fact(DisplayName = "accepts an empty list")]
    public void Accepts_an_empty_list() => Same(_loader, """
        _format_version: "1.1"
        services:
        - name: foo
          routes: []
          host: example.com
        """, Config(("services", new JsonArray(ServiceWith("""{"name":"foo","host":"example.com","routes":[]}""")))));

    [Fact(DisplayName = "accepts entities")]
    public void Accepts_entities()
    {
        var foo = ServiceWith("""{"name":"foo","protocol":"https","host":"example.com"}""");
        foo["routes"] = new JsonArray(
            RouteWith("""{"paths":["/path"],"path_handling":"v1"}"""),
            RouteWith("""{"hosts":["example.com"],"path_handling":"v1"}"""),
            RouteWith("""{"methods":["GET","POST"],"path_handling":"v1"}"""));
        var bar = ServiceWith("""{"name":"bar","host":"example.test","port":3000}""");
        bar["routes"] = new JsonArray(
            RouteWith("""{"paths":["/path"],"hosts":["example.com"],"methods":["GET","POST"],"path_handling":"v1"}"""));

        Same(_loader, """
            _format_version: "1.1"
            services:
            - name: foo
              host: example.com
              protocol: https
              routes:
                - path_handling: v1
                  paths:
                  - /path
                - path_handling: v1
                  hosts:
                  - example.com
                - path_handling: v1
                  methods: ["GET", "POST"]
            - name: bar
              host: example.test
              port: 3000
              routes:
                - path_handling: v1
                  paths:
                  - /path
                  hosts:
                  - example.com
                  methods: ["GET", "POST"]
            """, Config(("services", new JsonArray(foo, bar))));
    }
}
