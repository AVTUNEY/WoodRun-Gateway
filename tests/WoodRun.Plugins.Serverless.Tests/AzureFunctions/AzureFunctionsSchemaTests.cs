using WoodRun.Plugins.Serverless.AzureFunctions;
using WoodRun.Plugins.Testing;

namespace WoodRun.Plugins.Serverless.Tests.AzureFunctions;

public sealed class AzureFunctionsSchemaTests
{
    private static readonly AzureFunctionsDefinition _definition = new();

    [Fact(DisplayName = "Plugin: Azure Functions (schema) fills defaults")]
    public void Fills_defaults()
    {
        var config = PluginConfigValidator.Validate(_definition, """{"appname":"app","functionname":"fn"}""").Entity!["config"]!;

        Assert.Equal(600000, config["timeout"]!.GetValue<double>());
        Assert.Equal(60000, config["keepalive"]!.GetValue<double>());
        Assert.True(config["https"]!.GetValue<bool>());
        Assert.False(config["https_verify"]!.GetValue<bool>());
        Assert.Equal("azurewebsites.net", config["hostdomain"]!.GetValue<string>());
        Assert.Equal("api", config["routeprefix"]!.GetValue<string>());
    }

    [Theory(DisplayName = "Plugin: Azure Functions (schema) requires appname and functionname")]
    [InlineData("""{"functionname":"fn"}""", "appname")]
    [InlineData("""{"appname":"app"}""", "functionname")]
    public void Requires_fields(string config, string field) =>
        Assert.Equal("required field missing", PluginConfigValidator.Validate(_definition, config).ConfigError(field)!.GetValue<string>());

    [Theory(DisplayName = "Plugin: Azure Functions builds the function path like the reference")]
    [InlineData("api", "fn", "/api/fn")]
    [InlineData("/request/", "/test-func-name/", "/request/test-func-name")]
    [InlineData("", "fn", "/fn")]
    [InlineData(null, "fn", "/fn")]
    [InlineData("api", "/", "/api/")]
    public void Builds_paths(string? prefix, string function, string expected) =>
        Assert.Equal(expected, AzureFunctionsPath.Build(prefix, function));
}
