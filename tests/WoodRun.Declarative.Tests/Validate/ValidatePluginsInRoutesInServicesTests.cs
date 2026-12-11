using WoodRun.Declarative.Loading;
using WoodRun.Schema;

namespace WoodRun.Declarative.Tests.Validate;

public sealed class ValidatePluginsInRoutesInServicesTests
{
    private readonly DeclarativeConfigLoader _loader = DeclarativeTestKit.CreateLoader();

    [Fact(DisplayName = "accepts an empty list")]
    public void Accepts_an_empty_list() => DeclarativeTestKit.Valid(Validate("""
        _format_version: "1.1"
        services:
        - name: foo
          host: example.com
          routes:
          - name: foo
            methods: ["GET"]
            plugins: []
        """));

    [Fact(DisplayName = "accepts entities", Skip = SkipReasons.PluginSchemas)]
    public void Accepts_entities()
    {
    }

    [Fact(DisplayName = "verifies required fields")]
    public void Verifies_required_fields() => DeclarativeTestKit.Errors(
        """{"services":[{"routes":[{"plugins":[{"name":"required field missing"}]}]}]}""",
        Validate("""
            _format_version: "1.1"
            services:
            - name: foo
              url: https://example.com
              routes:
              - paths:
                - /
                plugins:
                - enabled: true
            """).Errors);

    [Fact(DisplayName = "performs regular validations")]
    public void Performs_regular_validations() => DeclarativeTestKit.Errors(
        """{"services":[{"routes":[{"plugins":[{"name":"plugin 'foo' not enabled; add it to the 'plugins' configuration property"}]}]}]}""",
        Validate("""
            _format_version: "1.1"
            services:
            - name: foo
              url: https://example.com
              routes:
              - paths:
                - /
                plugins:
                - name: foo
            """).Errors);

    [Fact(DisplayName = "does not accept additional foreign keys", Skip = SkipReasons.PluginSchemas)]
    public void Does_not_accept_additional_foreign_keys()
    {
    }

    private ValidationResult Validate(string yaml) => _loader.Schema.Validate(DeclarativeTestKit.Yaml(yaml));
}
