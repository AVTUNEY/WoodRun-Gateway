using WoodRun.Plugins.Testing;
using WoodRun.Plugins.Traffic.ResponseRatelimiting;

namespace WoodRun.Plugins.Traffic.Tests.ResponseRatelimiting;

public sealed class ResponseRatelimitingSchemaTests
{
    private static readonly ResponseRatelimitingDefinition _definition = new();

    [Theory(DisplayName = "Plugin: response-rate-limiting (schema) proper config validates")]
    [InlineData("""{"limits":{"video":{"second":1}}}""")]
    [InlineData("""{"limits":{"video":{"second":1,"minute":2,"hour":3,"day":4,"month":5,"year":6}}}""")]
    public void Accepts_proper_configs(string config) => AssertValid(config);

    [Fact(DisplayName = "Plugin: response-rate-limiting (schema) errors empty config")]
    public void Requires_limits()
    {
        Assert.Equal("required field missing", Error("{}", "limits"));
        Assert.Equal("length must be at least 1", Error("""{"limits":{}}""", "limits"));
    }

    [Fact(DisplayName = "Plugin: response-rate-limiting (schema) errors invalid limit")]
    public void Rejects_unknown_periods() =>
        Assert.Equal("unknown field", PluginConfigValidator.Validate(_definition, """{"limits":{"video":{"seco":1}}}""").ConfigError("limits")!["seco"]!.GetValue<string>());

    [Fact(DisplayName = "Plugin: response-rate-limiting (schema) errors limits: 'null' value does not cause 500, issue #8314")]
    public void Accepts_null_periods() => AssertValid("""{"limits":{"video":{"second":null,"minute":1}}}""");

    [Theory(DisplayName = "Plugin: response-rate-limiting (schema) errors limits: smaller unit is less than bigger unit")]
    [InlineData("""{"limits":{"video":{"second":2,"minute":1}}}""", "the limit for minute(1.0) cannot be lower than the limit for second(2.0)")]
    [InlineData("""{"limits":{"video":{"second":1,"minute":2,"hour":3,"day":4,"month":6,"year":5}}}""", "the limit for year(5.0) cannot be lower than the limit for month(6.0)")]
    public void Rejects_inverted_limits(string config, string expected) => Assert.Equal(expected, Error(config, "limits"));

    [Fact(DisplayName = "Plugin: response-rate-limiting (schema) errors invaldid unit type")]
    public void Rejects_a_number_instead_of_a_record() => Assert.Equal("expected a record", Error("""{"limits":{"second":10}}""", "limits"));

    [Fact(DisplayName = "Plugin: response-rate-limiting (schema) errors proper config validates with redis new structure")]
    public void Accepts_the_redis_structure() =>
        AssertValid("""{"limits":{"video":{"second":10}},"policy":"redis","redis":{"host":"localhost","port":6379,"database":0,"username":"test","password":"testXXX","ssl":true,"ssl_verify":false,"timeout":1100,"server_name":"redis.test"}}""");

    [Fact(DisplayName = "Plugin: response-rate-limiting (schema) errors proper config validates with redis legacy structure")]
    public void Accepts_the_legacy_redis_fields() =>
        AssertValid("""{"limits":{"video":{"second":10}},"policy":"redis","redis_host":"localhost","redis_port":6379,"redis_database":0,"redis_username":"test","redis_password":"testXXX","redis_ssl":true,"redis_ssl_verify":false,"redis_timeout":1100,"redis_server_name":"redis.test"}""");

    [Fact(DisplayName = "Plugin: response-rate-limiting (schema) errors verifies that redis required fields are supplied")]
    public void Requires_a_redis_host() =>
        Assert.Equal("required field missing", PluginConfigValidator.Validate(_definition, """{"limits":{"video":{"second":10}},"policy":"redis","redis":{"port":6379,"database":0,"username":"test","password":"testXXX","ssl":true,"ssl_verify":false,"timeout":1100,"server_name":"redis.test"}}""").ConfigError("redis")!["host"]!.GetValue<string>());

    [Fact]
    public void Requires_at_least_one_period() =>
        Assert.False(PluginConfigValidator.Validate(_definition, """{"limits":{"video":{}}}""").IsValid);

    [Fact]
    public void Defaults_the_increment_header_to_the_woodrun_name()
    {
        var config = PluginConfigValidator.Validate(_definition, """{"limits":{"video":{"second":1}}}""").Entity!["config"]!;

        Assert.Equal("x-woodrun-limit", config["header_name"]!.GetValue<string>());
        Assert.Equal("consumer", config["limit_by"]!.GetValue<string>());
        Assert.False(config["block_on_first_violation"]!.GetValue<bool>());
    }

    private static void AssertValid(string config)
    {
        var validation = PluginConfigValidator.Validate(_definition, config);
        Assert.True(validation.IsValid, RawJson.Of(validation.Errors?.ToJson()));
    }

    private static string? Error(string config, string field) =>
        PluginConfigValidator.Validate(_definition, config).ConfigError(field)?.GetValue<string>();
}
