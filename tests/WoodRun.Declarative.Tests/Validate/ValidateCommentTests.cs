using WoodRun.Declarative.Loading;
using WoodRun.Schema;

namespace WoodRun.Declarative.Tests.Validate;

public sealed class ValidateCommentTests
{
    private readonly DeclarativeConfigLoader _loader = DeclarativeTestKit.CreateLoader();

    [Fact(DisplayName = "accepts a string")]
    public void Accepts_a_string()
    {
        DeclarativeTestKit.Errors("""{"_comment":"expected a string"}""", Validate("_format_version: \"1.1\"\n_comment: 1234").Errors);
        DeclarativeTestKit.Valid(Validate("_format_version: \"1.1\"\n_comment: \"1234\" # this is how yaml works!"));
        DeclarativeTestKit.Errors("""{"_comment":"expected a string"}""", Validate("_format_version: \"1.1\"\n_comment:\n  foo: bar").Errors);
        DeclarativeTestKit.Valid(Validate("_format_version: \"1.1\"\n_comment: I am a happy comment!"));
    }

    private ValidationResult Validate(string yaml) => _loader.Schema.Validate(DeclarativeTestKit.Yaml(yaml));
}
