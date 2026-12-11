using WoodRun.Declarative.Loading;
using WoodRun.Schema;

namespace WoodRun.Declarative.Tests.Validate;

public sealed class ValidateFormatVersionTests
{
    private readonly DeclarativeConfigLoader _loader = DeclarativeTestKit.CreateLoader();

    [Fact(DisplayName = "requires version 1.1 or 2.1 or 3.0")]
    public void Requires_version_1_1_or_2_1_or_3_0()
    {
        DeclarativeTestKit.Errors("""{"_format_version":"expected a string"}""", Validate("_format_version: 1.1").Errors);
        DeclarativeTestKit.Errors("""{"_format_version":"expected one of: 1.1, 2.1, 3.0"}""", Validate("_format_version: \"foobar\"").Errors);
        DeclarativeTestKit.Valid(Validate("_format_version: \"1.1\""));
        DeclarativeTestKit.Valid(Validate("_format_version: \"2.1\""));
    }

    private ValidationResult Validate(string yaml) => _loader.Schema.Validate(DeclarativeTestKit.Yaml(yaml));
}
