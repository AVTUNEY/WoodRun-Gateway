using WoodRun.Declarative.Loading;
using WoodRun.Schema;

namespace WoodRun.Declarative.Tests.Validate;

public sealed class ValidateIgnoreTests
{
    private readonly DeclarativeConfigLoader _loader = DeclarativeTestKit.CreateLoader();

    [Fact(DisplayName = "accepts an array of anything")]
    public void Accepts_an_array_of_anything()
    {
        DeclarativeTestKit.Errors("""{"_ignore":"expected an array"}""", Validate("_format_version: \"1.1\"\n_ignore: 1234").Errors);
        DeclarativeTestKit.Valid(Validate("_format_version: \"1.1\"\n_ignore:\n- 1234"));
        DeclarativeTestKit.Errors("""{"_ignore":"expected an array"}""", Validate("_format_version: \"1.1\"\n_ignore:\n  foo: bar\n  bla: 123").Errors);
        DeclarativeTestKit.Valid(Validate("""
            _format_version: "1.1"
            _ignore:
            - foo: bar
              bla: 123
            - "Hello, world"
            - 1234
            """));
    }

    private ValidationResult Validate(string yaml) => _loader.Schema.Validate(DeclarativeTestKit.Yaml(yaml));
}
