using WoodRun.Declarative.Loading;
using static WoodRun.Declarative.Tests.ProcessAutoFields.SelectProcessing;

namespace WoodRun.Declarative.Tests.ProcessAutoFields;

public sealed class ProcessAutoFieldsPluginsInServicesTests
{
    private readonly DeclarativeConfigLoader _loader = DeclarativeTestKit.CreateLoader();

    [Fact(DisplayName = "accepts an empty list")]
    public void Accepts_an_empty_list() => Same(_loader, """
        _format_version: "1.1"
        services:
        - name: foo
          plugins: []
          host: example.com
        """, Config(("services", new JsonArray(ServiceWith("""{"name":"foo","host":"example.com","plugins":[]}""")))));

    [Fact(DisplayName = "accepts entities", Skip = SkipReasons.PluginSchemas)]
    public void Accepts_entities()
    {
    }
}
