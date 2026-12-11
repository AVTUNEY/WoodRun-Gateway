using WoodRun.Plugins.Logging.HttpLog;
using WoodRun.Plugins.Testing;

namespace WoodRun.Plugins.Logging.Tests.HttpLog;

public sealed class HttpLogSchemaTests
{
    private static readonly HttpLogDefinition _definition = new();

    [Theory(DisplayName = "Plugin: http-log (schema) accepts")]
    [InlineData("""{"http_endpoint":"http://myservice.test/path"}""")]
    [InlineData("""{"http_endpoint":"http://bob:password@myservice.test/path"}""")]
    [InlineData("""{"http_endpoint":"http://myservice.test/path","headers":{"X-My-Header":"123","X-Your-Header":"abc"}}""")]
    [InlineData("""{"http_endpoint":"http://myservice.test/path","headers":{"Content-LeNgth":"1"}}""")]
    public void Accepts_valid_configs(string config) =>
        Assert.True(PluginConfigValidator.Validate(_definition, config).IsValid);

    [Theory(DisplayName = "Plugin: http-log (schema) rejects headers")]
    [InlineData("""{"X-My-Header":""}""", "length must be at least 1")]
    [InlineData("""{"X-My-Header":"123","Host":"MyHost"}""", "cannot contain 'Host' header")]
    [InlineData("""{"coNTEnt-Length":"123"}""", "cannot contain 'Content-Length' header")]
    [InlineData("""{"coNTEnt-Type":"bad"}""", "cannot contain 'Content-Type' header")]
    public void Rejects_headers(string headers, string expected) =>
        Assert.Equal(expected, PluginConfigValidator.Validate(_definition, """{"http_endpoint":"http://myservice.test/path","headers":""" + headers + "}").ConfigError("headers")!.GetValue<string>());

    [Fact(DisplayName = "Plugin: http-log (schema) does not accept userinfo in URL and 'Authorization' header")]
    public void Rejects_userinfo_with_authorization() =>
        Assert.Equal(
            "specifying both an 'Authorization' header and user info in 'http_endpoint' is not allowed",
            PluginConfigValidator.Validate(_definition, """{"http_endpoint":"http://hi:there@myservice.test/path","headers":{"AuthoRIZATion":"bad"}}""").ConfigError()!.GetValue<string>());

    [Fact(DisplayName = "custom fields by lua are refused (D42)")]
    public void Refuses_lua_custom_fields() =>
        Assert.False(PluginConfigValidator.Validate(_definition, """{"http_endpoint":"http://myservice.test/path","custom_fields_by_lua":{"foo":"return 'bar'"}}""").IsValid);

    [Fact]
    public void Fills_queue_defaults()
    {
        var queue = PluginConfigValidator.Validate(_definition, """{"http_endpoint":"http://myservice.test/path"}""").Entity!["config"]!["queue"]!;

        Assert.Equal(1, queue["max_batch_size"]!.GetValue<double>());
        Assert.Equal(10000, queue["max_entries"]!.GetValue<double>());
        Assert.Equal(1, queue["concurrency_limit"]!.GetValue<double>());
    }
}
