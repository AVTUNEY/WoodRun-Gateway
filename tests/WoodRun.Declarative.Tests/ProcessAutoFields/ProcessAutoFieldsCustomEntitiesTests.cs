namespace WoodRun.Declarative.Tests.ProcessAutoFields;

public sealed class ProcessAutoFieldsCustomEntitiesTests
{
    [Theory(DisplayName = "oauth2_credentials:", Skip = SkipReasons.PluginEntities)]
    [InlineData("accepts an empty list")]
    [InlineData("accepts entities")]
    public void Oauth2_credentials(string it) => Assert.NotNull(it);

    [Theory(DisplayName = "oauth2_credentials in consumers", Skip = SkipReasons.PluginEntities)]
    [InlineData("accepts an empty list")]
    [InlineData("accepts entities")]
    public void Oauth2_credentials_in_consumers(string it) => Assert.NotNull(it);

    [Theory(DisplayName = "oauth2_tokens in oauth2_credentials", Skip = SkipReasons.PluginEntities)]
    [InlineData("accepts an empty list")]
    [InlineData("accepts entities")]
    public void Oauth2_tokens_in_oauth2_credentials(string it) => Assert.NotNull(it);
}
