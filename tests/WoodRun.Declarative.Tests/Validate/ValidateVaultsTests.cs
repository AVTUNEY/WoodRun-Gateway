using WoodRun.Declarative.Loading;

namespace WoodRun.Declarative.Tests.Validate;

public sealed class ValidateVaultsTests
{
    private readonly DeclarativeConfigLoader _loader = DeclarativeTestKit.CreateLoader();

    [Fact(DisplayName = "accepts vaults (underscore)")]
    public void Accepts_vaults_underscore() => DeclarativeTestKit.Valid(_loader.Schema.Validate(DeclarativeTestKit.Yaml("""
        _format_version: "1.1"
        vaults:
        - prefix: aba
          config:
            prefix: "BANANA_"
          description: "Banana vault"
          tags: ~
          name: env
        """)));

    [Fact(DisplayName = "accepts vaults (dash)")]
    public void Accepts_vaults_dash() => DeclarativeTestKit.Valid(_loader.Schema.Validate(DeclarativeTestKit.Yaml("""
        _format_version: "1.1"
        vaults:
        - prefix: aba
          config:
            prefix: "BANANA-"
          description: "Banana vault"
          tags: ~
          name: env
        """)));
}
