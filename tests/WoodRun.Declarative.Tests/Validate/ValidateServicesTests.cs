using WoodRun.Declarative.Loading;
using WoodRun.Schema;

namespace WoodRun.Declarative.Tests.Validate;

public sealed class ValidateServicesTests
{
    private readonly DeclarativeConfigLoader _loader = DeclarativeTestKit.CreateLoader();

    [Fact(DisplayName = "accepts an empty list")]
    public void Accepts_an_empty_list() => DeclarativeTestKit.Valid(Validate("""
        _format_version: "1.1"
        services:
        """));

    [Fact(DisplayName = "accepts entities")]
    public void Accepts_entities() => DeclarativeTestKit.Valid(Validate("""
        _format_version: "1.1"
        services:
        - name: foo
          host: example.com
          protocol: https
          _comment: my comment
          _ignore:
          - foo: bar
        - name: bar
          host: example.test
          port: 3000
          _comment: my comment
          _ignore:
          - foo: bar
        """));

    [Fact(DisplayName = "verifies required fields")]
    public void Verifies_required_fields() => DeclarativeTestKit.Errors(
        """{"services":[{"host":"required field missing"}]}""",
        Validate("""
            _format_version: "1.1"
            services:
            - name: foo
            """).Errors);

    [Fact(DisplayName = "performs regular validations")]
    public void Performs_regular_validations() => DeclarativeTestKit.Errors(
        """
        {"services":[{
          "host":"expected a string",
          "path":"must not have empty segments",
          "port":"value should be between 0 and 65535",
          "protocol":"expected one of: grpc, grpcs, http, https, tcp, tls, tls_passthrough, udp",
          "retries":"value should be between 0 and 32767"}]}
        """,
        Validate("""
            _format_version: "1.1"
            services:
            - name: foo
              retries: -1
              protocol: foo
              host: 1234
              port: 99999
              path: /foo//bar/
            """).Errors);

    [Fact(DisplayName = "allows url shorthand")]
    public void Allows_url_shorthand() => DeclarativeTestKit.Valid(Validate("""
        _format_version: "1.1"
        services:
        - name: foo
          url: https://example.com:8000/hello/world
        """));

    private ValidationResult Validate(string yaml) => _loader.Schema.Validate(DeclarativeTestKit.Yaml(yaml));
}
