using System.Text.Json.Nodes;
using WoodRun.Plugins.Testing;
using WoodRun.Plugins.Traffic.ResponseRatelimiting;

namespace WoodRun.Plugins.Traffic.Tests.ResponseRatelimiting;

public sealed class ResponseRatelimitingIntegrationApiTests
{
    private const string NoDeprecationLog = "WoodRun does not write deprecation warnings for shorthand fields to a log file";

    private static readonly ResponseRatelimitingDefinition _definition = new();

    [Fact(DisplayName = "Plugin: rate-limiting (integration) creating rate-limiting plugins using api allows to create a plugin with new redis configuration")]
    public void Keeps_the_new_redis_configuration()
    {
        const string Redis = """{"host":"localhost","port":6379,"username":"test1","password":"testX","database":1,"timeout":1100,"ssl":true,"ssl_verify":true,"server_name":"example.test"}""";

        var config = Validate(string.Concat("""{"limits":{"video":{"minute":100}},"policy":"redis","redis":""", Redis, "}"));

        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(Redis), config["redis"]));
    }

    [Fact(DisplayName = "Plugin: rate-limiting (integration) creating rate-limiting plugins using api allows to create a plugin with legacy redis configuration")]
    public void Writes_the_legacy_redis_configuration_into_the_new_structure()
    {
        var config = Validate("""{"limits":{"video":{"minute":100}},"policy":"redis","redis_host":"custom-host.example.test","redis_port":55000,"redis_username":"test1","redis_password":"testX","redis_database":1,"redis_timeout":3400,"redis_ssl":true,"redis_ssl_verify":true,"redis_server_name":"example.test"}""");

        Assert.True(JsonNode.DeepEquals(
            JsonNode.Parse("""{"host":"custom-host.example.test","port":55000,"username":"test1","password":"testX","database":1,"timeout":3400,"ssl":true,"ssl_verify":true,"server_name":"example.test"}"""),
            config["redis"]));
    }

    [Fact(DisplayName = "Plugin: rate-limiting (integration) creating rate-limiting plugins using api logs the deprecation of legacy redis fields", Skip = NoDeprecationLog)]
    public void Logs_the_deprecation_of_legacy_redis_fields()
    {
    }

    private static JsonNode Validate(string config)
    {
        var validation = PluginConfigValidator.Validate(_definition, config);
        Assert.True(validation.IsValid, RawJson.Of(validation.Errors?.ToJson()));
        return validation.Entity!["config"]!;
    }
}
