using WoodRun.Declarative.Loading;

namespace WoodRun.Declarative.Tests.Validate;

public sealed class ValidatePluginsTests
{
    private readonly DeclarativeConfigLoader _loader = DeclarativeTestKit.CreateLoader();

    [Fact(DisplayName = "accepts an empty list")]
    public void Accepts_an_empty_list() =>
        DeclarativeTestKit.Valid(_loader.Schema.Validate(DeclarativeTestKit.Yaml("_format_version: \"1.1\"\nplugins:\n")));

    [Fact(DisplayName = "accepts entities", Skip = SkipReasons.PluginSchemas)]
    public void Accepts_entities()
    {
    }

    [Fact(DisplayName = "allows foreign relationships as strings", Skip = SkipReasons.PluginSchemas)]
    public void Allows_foreign_relationships_as_strings()
    {
    }

    [Fact(DisplayName = "reports a plugin that is not enabled")]
    public void Reports_a_plugin_that_is_not_enabled() => DeclarativeTestKit.Errors(
        """{"plugins":[{"name":"plugin 'key-auth' not enabled; add it to the 'plugins' configuration property"}]}""",
        _loader.Schema.Validate(DeclarativeTestKit.Yaml("""
            _format_version: "1.1"
            plugins:
              - name: key-auth
                route: foo
            """)).Errors);
}
