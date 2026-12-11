using WoodRun.Plugins.Testing;
using WoodRun.Plugins.Traffic.RateLimiting;

namespace WoodRun.Plugins.Traffic.Tests.RateLimiting;

public sealed class RateLimitingSchemaTests
{
    private static readonly RateLimitingDefinition _definition = new();

    [Theory(DisplayName = "Plugin: rate-limiting (schema) proper config validates")]
    [InlineData("""{"second":10}""")]
    [InlineData("""{"second":10,"minute":20,"hour":30,"day":40,"month":50,"year":60}""")]
    [InlineData("""{"second":10,"limit_by":"header","header_name":"X-App-Version"}""")]
    [InlineData("""{"second":10,"limit_by":"path","path":"/request"}""")]
    [InlineData("""{"second":10,"policy":"redis","redis":{"host":"localhost","port":6379,"server_name":"redis.test"}}""")]
    [InlineData("""{"second":10,"policy":"redis","redis_host":"localhost","redis_port":6379,"redis_database":0,"redis_username":"test","redis_password":"testXXX","redis_ssl":true,"redis_ssl_verify":false,"redis_timeout":1100,"redis_server_name":"redis.test"}""")]
    public void Accepts_valid_configs(string config) =>
        Assert.True(PluginConfigValidator.Validate(_definition, config).IsValid, RawJson.Of(PluginConfigValidator.Validate(_definition, config).Errors?.ToJson()));

    [Theory(DisplayName = "Plugin: rate-limiting (schema) limits: smaller unit is less than bigger unit")]
    [InlineData("""{"second":20,"hour":10}""", "The limit for hour(10.0) cannot be lower than the limit for second(20.0)")]
    [InlineData("""{"second":10,"minute":20,"hour":30,"day":40,"month":60,"year":50}""", "The limit for year(50.0) cannot be lower than the limit for month(60.0)")]
    public void Rejects_inverted_limits(string config, string expected) =>
        Assert.Equal(expected, PluginConfigValidator.Validate(_definition, config).ConfigError()!.GetValue<string>());

    [Fact(DisplayName = "Plugin: rate-limiting (schema) invalid limit")]
    public void Requires_a_limit() =>
        Assert.Equal(
            """["at least one of these fields must be non-empty: 'config.second', 'config.minute', 'config.hour', 'config.day', 'config.month', 'config.year'"]""",
            RawJson.Of(PluginConfigValidator.Validate(_definition, "{}").Errors!.ToJson()["@entity"]));

    [Theory(DisplayName = "Plugin: rate-limiting (schema) required fields for limit_by and policy")]
    [InlineData("""{"second":10,"limit_by":"header"}""", "header_name")]
    [InlineData("""{"second":10,"limit_by":"path"}""", "path")]
    public void Requires_dependent_fields(string config, string field) =>
        Assert.Equal("required field missing", PluginConfigValidator.Validate(_definition, config).ConfigError(field)!.GetValue<string>());

    [Fact(DisplayName = "Plugin: rate-limiting (schema) verifies that redis required fields are supplied")]
    public void Requires_a_redis_host() =>
        Assert.Equal("required field missing", PluginConfigValidator.Validate(_definition, """{"second":10,"policy":"redis","redis":{"port":6379}}""").ConfigError("redis")!["host"]!.GetValue<string>());

    [Fact]
    public void Refuses_sync_rate_without_redis() =>
        Assert.Equal("sync_rate can only be used with the redis policy", PluginConfigValidator.Validate(_definition, """{"second":10,"sync_rate":1}""").ConfigError()!.GetValue<string>());

    [Fact]
    public void Maps_legacy_redis_fields() =>
        Assert.Equal("localhost", PluginConfigValidator.Validate(_definition, """{"second":10,"policy":"redis","redis_host":"localhost"}""").Entity!["config"]!["redis"]!["host"]!.GetValue<string>());
}
