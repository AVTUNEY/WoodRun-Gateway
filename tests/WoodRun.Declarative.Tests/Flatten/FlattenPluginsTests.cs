using WoodRun.Declarative.Loading;

namespace WoodRun.Declarative.Tests.Flatten;

public sealed class FlattenPluginsTests
{
    private readonly DeclarativeConfigLoader _loader = DeclarativeTestKit.CreateLoader();

    [Fact(DisplayName = "accepts an empty list")]
    public void Accepts_an_empty_list()
    {
        var result = _loader.Flatten(DeclarativeTestKit.Yaml("""
            _format_version: "1.1"
            plugins:
            """));

        Idempotent.Same("{}", result.Entities);
    }

    [Fact(DisplayName = "accepts entities", Skip = SkipReasons.PluginSchemas)]
    public void Accepts_entities()
    {
    }

    [Fact(DisplayName = "fails with missing foreign relationships", Skip = SkipReasons.PluginSchemas)]
    public void Fails_with_missing_foreign_relationships()
    {
    }

    [Fact(DisplayName = "succeeds with present foreign relationships", Skip = SkipReasons.PluginSchemas)]
    public void Succeeds_with_present_foreign_relationships()
    {
    }
}
