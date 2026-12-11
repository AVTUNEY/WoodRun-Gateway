using WoodRun.Plugins.Testing;
using WoodRun.Plugins.Traffic.Cors;

namespace WoodRun.Plugins.Traffic.Tests.Cors;

public sealed class CorsSchemaTests
{
    private static readonly CorsDefinition _definition = new();

    [Theory(DisplayName = "origins in cors schema validates")]
    [InlineData("*")]
    [InlineData("example.com")]
    [InlineData(@".*\.example(?:-foo)?\.com")]
    public void Accepts_origins(string origin) =>
        Assert.True(PluginConfigValidator.Validate(_definition, $$"""{"origins":["{{origin.Replace(@"\", @"\\", StringComparison.Ordinal)}}"]}""").IsValid);

    [Fact(DisplayName = "origins in cors schema errors with invalid regex in origins")]
    public void Rejects_invalid_regex()
    {
        var result = PluginConfigValidator.Validate(_definition, """{"origins":[".*.example.com","invalid_**regex"]}""");

        Assert.Equal("'invalid_**regex' is not a valid regex", result.ConfigError("origins")![1]!.GetValue<string>());
    }

    [Theory(DisplayName = "methods in cors schema should allow")]
    [InlineData("HEAD")]
    [InlineData("GET")]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    [InlineData("DELETE")]
    [InlineData("OPTIONS")]
    [InlineData("TRACE")]
    [InlineData("CONNECT")]
    public void Accepts_methods(string method) =>
        Assert.True(PluginConfigValidator.Validate(_definition, $$"""{"methods":["{{method}}"]}""").IsValid);

    [Fact(DisplayName = "methods in cors schema errors with invalid method")]
    public void Rejects_unknown_methods() =>
        Assert.Equal(
            "expected one of: GET, HEAD, PUT, PATCH, POST, DELETE, OPTIONS, TRACE, CONNECT",
            PluginConfigValidator.Validate(_definition, """{"methods":["FAKE"]}""").ConfigError("methods")![0]!.GetValue<string>());

    [Fact]
    public void Defaults_every_method() =>
        Assert.Equal(9, PluginConfigValidator.Validate(_definition, "{}").Entity!["config"]!["methods"]!.AsArray().Count);

    [Fact]
    public void Refuses_a_consumer() =>
        Assert.False(PluginConfigValidator.Validate(_definition, "{}", """{"consumer":{"id":"a3ad71a8-6685-4b03-a101-980a953544f6"}}""").IsValid);
}
