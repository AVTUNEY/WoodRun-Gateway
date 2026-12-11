using WoodRun.Declarative.Loading;
using WoodRun.Schema;

namespace WoodRun.Declarative.Tests.Validate;

public sealed class ValidateRoutesInServicesTests
{
    private readonly DeclarativeConfigLoader _loader = DeclarativeTestKit.CreateLoader();

    [Fact(DisplayName = "accepts an empty list")]
    public void Accepts_an_empty_list() => DeclarativeTestKit.Valid(Validate("""
        _format_version: "1.1"
        services:
        - name: foo
          routes: []
          host: example.com
        """));

    [Fact(DisplayName = "accepts entities")]
    public void Accepts_entities() => DeclarativeTestKit.Valid(Validate("""
        _format_version: "1.1"
        services:
        - name: foo
          host: example.com
          protocol: https
          routes:
            - paths:
              - /path
            - hosts:
              - example.com
            - methods: ["GET", "POST"]
        - name: bar
          host: example.test
          port: 3000
          routes:
            - paths:
              - /path
              hosts:
              - example.com
              methods: ["GET", "POST"]
        """));

    [Fact(DisplayName = "verifies required fields")]
    public void Verifies_required_fields() => DeclarativeTestKit.Errors(
        """{"services":[{"routes":[{"@entity":["must set one of 'methods', 'hosts', 'headers', 'paths', 'snis' when 'protocols' is 'https'"]}]}]}""",
        Validate("""
            _format_version: "1.1"
            services:
            - name: foo
              url: https://example.com
              routes:
              - preserve_host: true
            """).Errors);

    [Fact(DisplayName = "performs regular validations")]
    public void Performs_regular_validations() => DeclarativeTestKit.Errors(
        """{"services":[{"routes":[{"paths":["should start with: / (fixed path) or ~/ (regex path)"]}]}]}""",
        Validate("""
            _format_version: "1.1"
            services:
            - name: foo
              url: https://example.com
              routes:
              - name: foo
                paths:
                - bla
            """).Errors);

    [Fact(DisplayName = "does not accept a foreign key to the parent service")]
    public void Does_not_accept_a_foreign_key_to_the_parent_service() => DeclarativeTestKit.Errors(
        """{"services":[{"routes":[{"service":"value must be null"}]}]}""",
        Validate("""
            _format_version: "1.1"
            services:
            - name: foo
              url: https://example.com
              routes:
              - paths:
                - /
                service: foo
            """).Errors);

    private ValidationResult Validate(string yaml) => _loader.Schema.Validate(DeclarativeTestKit.Yaml(yaml));
}
