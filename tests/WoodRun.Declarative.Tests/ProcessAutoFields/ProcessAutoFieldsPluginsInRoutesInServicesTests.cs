using WoodRun.Declarative.Loading;
using static WoodRun.Declarative.Tests.ProcessAutoFields.SelectProcessing;

namespace WoodRun.Declarative.Tests.ProcessAutoFields;

public sealed class ProcessAutoFieldsPluginsInRoutesInServicesTests
{
    private readonly DeclarativeConfigLoader _loader = DeclarativeTestKit.CreateLoader();

    [Fact(DisplayName = "accepts an empty list")]
    public void Accepts_an_empty_list()
    {
        var service = ServiceWith("""{"name":"foo","protocol":"https","host":"example.com"}""");
        service["routes"] = new JsonArray(RouteWith("""{"name":"foo","methods":["GET"],"path_handling":"v1","plugins":[]}"""));

        Same(_loader, """
            _format_version: "1.1"
            services:
            - name: foo
              host: example.com
              protocol: https
              routes:
              - name: foo
                path_handling: v1
                methods: ["GET"]
                plugins:
            """, Config(("services", new JsonArray(service))));
    }

    [Fact(DisplayName = "accepts entities", Skip = SkipReasons.PluginSchemas)]
    public void Accepts_entities()
    {
    }
}
