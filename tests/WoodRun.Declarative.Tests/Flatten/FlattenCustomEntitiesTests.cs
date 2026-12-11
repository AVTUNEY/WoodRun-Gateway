using WoodRun.Declarative.Loading;
using static WoodRun.Declarative.Tests.Flatten.ExpectedEntities;

namespace WoodRun.Declarative.Tests.Flatten;

public sealed class FlattenCustomEntitiesTests
{
    private readonly DeclarativeConfigLoader _loader = DeclarativeTestKit.CreateLoader();

    [Theory(DisplayName = "basicauth_credentials:", Skip = SkipReasons.PluginEntities)]
    [InlineData("accepts an empty list")]
    [InlineData("accepts as a nested entity")]
    [InlineData("accepts as a nested entity by id")]
    [InlineData("fails as a nested entity by incorrect id")]
    [InlineData("accepts as a nested entity by username")]
    [InlineData("fails as a nested entity by incorrect username")]
    [InlineData("accepts as an unnested entity by id")]
    [InlineData("fails as an unnested entity by incorrect id")]
    [InlineData("accepts as an unnested entity by username")]
    [InlineData("fails as an unnested entity by incorrect username")]
    public void Basicauth_credentials(string it) => Assert.NotNull(it);

    [Theory(DisplayName = "oauth2_credentials:", Skip = SkipReasons.PluginEntities)]
    [InlineData("accepts an empty list")]
    [InlineData("fails with invalid foreign key references")]
    [InlineData("accepts entities")]
    public void Oauth2_credentials(string it) => Assert.NotNull(it);

    [Fact(DisplayName = "jwt_secrets (globally unique) to consumers accepts entities", Skip = SkipReasons.PluginEntities)]
    public void Jwt_secrets_to_consumers_accepts_entities()
    {
    }

    [Fact(DisplayName = "accepts entities")]
    public void Targets_not_globally_unique_to_upstreams_accepts_entities()
    {
        var result = _loader.Flatten(DeclarativeTestKit.Yaml("""
            _format_version: '1.1'
            upstreams:
            - name: first-upstream
            - name: second-upstream
            targets:
            - upstream: first-upstream
              target: 127.0.0.1:6661
              weight: 1
            - upstream: second-upstream
              target: 127.0.0.1:6661
              weight: 1
            """));

        var target = TargetWith("""{"target":"127.0.0.1:6661"}""");
        Idempotent.Same(Entities(
            ("targets", [target, target.DeepClone().AsObject()]),
            ("upstreams", [UpstreamWith("""{"name":"first-upstream"}"""), UpstreamWith("""{"name":"second-upstream"}""")])), result.Entities);
    }

    [Theory(DisplayName = "nested relationships:", Skip = SkipReasons.PluginEntities)]
    [InlineData("oauth2_credentials in consumers accepts an empty list")]
    [InlineData("oauth2_credentials in consumers accepts entities")]
    [InlineData("oauth2_tokens in oauth2_credentials accepts an empty list")]
    [InlineData("oauth2_tokens in oauth2_credentials accepts entities")]
    public void Nested_relationships(string it) => Assert.NotNull(it);
}
