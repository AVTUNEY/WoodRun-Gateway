using WoodRun.Plugins.Logging.FileLog;
using WoodRun.Plugins.Testing;

namespace WoodRun.Plugins.Logging.Tests.FileLog;

public sealed class FileLogSchemaTests
{
    private static readonly FileLogDefinition _definition = new();

    [Theory(DisplayName = "Plugin: file-log (schema) accepts valid paths")]
    [InlineData("/tmp/log.txt")]
    [InlineData("/tmp/with space/log.txt")]
    public void Accepts_paths(string path) =>
        Assert.True(PluginConfigValidator.Validate(_definition, $$"""{"path":"{{path}}"}""").IsValid);

    [Theory(DisplayName = "Plugin: file-log (schema) rejects invalid paths")]
    [InlineData("/tmp/bad&name")]
    [InlineData(" /tmp/leading")]
    [InlineData("/tmp/trailing ")]
    [InlineData("/tmp/star*")]
    public void Rejects_paths(string path) =>
        Assert.Equal("not a valid filename", PluginConfigValidator.Validate(_definition, $$"""{"path":"{{path}}"}""").ConfigError("path")!.GetValue<string>());

    [Fact]
    public void Requires_a_path() =>
        Assert.Equal("required field missing", PluginConfigValidator.Validate(_definition, "{}").ConfigError("path")!.GetValue<string>());
}
