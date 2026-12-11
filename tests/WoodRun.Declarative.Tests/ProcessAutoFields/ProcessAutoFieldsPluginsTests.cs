using WoodRun.Declarative.Loading;
using static WoodRun.Declarative.Tests.ProcessAutoFields.SelectProcessing;

namespace WoodRun.Declarative.Tests.ProcessAutoFields;

public sealed class ProcessAutoFieldsPluginsTests
{
    private readonly DeclarativeConfigLoader _loader = DeclarativeTestKit.CreateLoader();

    [Fact(DisplayName = "accepts an empty list")]
    public void Accepts_an_empty_list() => Same(_loader, """
        _format_version: "1.1"
        plugins:
        """, Config(("plugins", new JsonArray())));

    [Fact(DisplayName = "accepts entities", Skip = SkipReasons.PluginSchemas)]
    public void Accepts_entities()
    {
    }

    [Fact(DisplayName = "allows foreign relationships as strings", Skip = SkipReasons.PluginSchemas)]
    public void Allows_foreign_relationships_as_strings()
    {
    }
}
