using WoodRun.Plugins.Testing;
using WoodRun.Plugins.Traffic.Redirect;

namespace WoodRun.Plugins.Traffic.Tests.Redirect;

public sealed class RedirectSchemaTests
{
    private static readonly RedirectDefinition _definition = new();

    [Theory(DisplayName = "Plugin: redirect (schema) accepts")]
    [InlineData("""{"status_code":404,"location":"https://example.com"}""")]
    [InlineData("""{"location":"https://example.com"}""")]
    public void Accepts_valid_configs(string config) =>
        Assert.True(PluginConfigValidator.Validate(_definition, config).IsValid);

    [Theory(DisplayName = "Plugin: redirect (schema) errors")]
    [InlineData("""{"status_code":"abcd","location":"https://example.com"}""", "status_code", "expected an integer")]
    [InlineData("""{"status_code":null,"location":"https://example.com"}""", "status_code", "required field missing")]
    [InlineData("""{"status_code":99,"location":"https://example.com"}""", "status_code", "value should be between 100 and 599")]
    [InlineData("""{"status_code":600,"location":"https://example.com"}""", "status_code", "value should be between 100 and 599")]
    [InlineData("""{"status_code":301}""", "location", "required field missing")]
    [InlineData("""{"status_code":301,"location":"definitely_not_a_url"}""", "location", "missing host in url")]
    [InlineData("""{"status_code":301,"location":"https://example.com","keep_incoming_path":"invalid"}""", "keep_incoming_path", "expected a boolean")]
    public void Rejects_invalid_configs(string config, string field, string expected) =>
        Assert.Equal(expected, PluginConfigValidator.Validate(_definition, config).ConfigError(field)!.GetValue<string>());
}
