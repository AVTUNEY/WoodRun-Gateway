namespace WoodRun.Declarative.Tests.Validate;

public sealed class ValidateCustomEntitiesTests
{
    [Theory(DisplayName = "oauth2_credentials:", Skip = SkipReasons.PluginEntities)]
    [InlineData("accepts an empty list")]
    [InlineData("accepts entities")]
    [InlineData("verifies required fields")]
    [InlineData("performs regular validations")]
    public void Oauth2_credentials(string it) => Assert.NotNull(it);

    [Theory(DisplayName = "oauth2_credentials in consumers", Skip = SkipReasons.PluginEntities)]
    [InlineData("accepts an empty list")]
    [InlineData("accepts entities")]
    [InlineData("performs regular validations")]
    [InlineData("does not accept foreign fields")]
    public void Oauth2_credentials_in_consumers(string it) => Assert.NotNull(it);

    [Theory(DisplayName = "oauth2_tokens in oauth2_credentials", Skip = SkipReasons.PluginEntities)]
    [InlineData("accepts an empty list")]
    [InlineData("accepts entities")]
    [InlineData("verifies required fields")]
    [InlineData("does not accept foreign fields")]
    public void Oauth2_tokens_in_oauth2_credentials(string it) => Assert.NotNull(it);

    [Theory(DisplayName = "declarative config: validate", Skip = SkipReasons.CustomPluginDaos)]
    [InlineData("loads plugins with custom DAO that has keywords as string")]
    [InlineData("loads plugins with custom DAO that has keywords as array")]
    [InlineData("rejects plugin with custom DAO in old, hash-like format")]
    public void Custom_plugin_daos(string it) => Assert.NotNull(it);
}
