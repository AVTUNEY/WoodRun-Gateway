using System.Text.Json.Nodes;
using WoodRun.Pdk.Plugins;
using WoodRun.Plugins.Testing;
using WoodRun.Plugins.Traffic.Acme;

namespace WoodRun.Plugins.Traffic.Tests.Acme;

public sealed class AcmeRedisNamespaceValidationTests
{
    private static readonly AcmeDefinition _definition = new(PluginServices.Default);

    public static TheoryData<string> ReservedWords => [.. AcmeReservedWords.All];

    [Fact(DisplayName = "Plugin: acme (storage.redis) validate redis namespace: successfully create acme plugin with valid namespace")]
    public void Accepts_valid_namespace()
    {
        var redis = """{"host":"localhost","port":6379,"password":"test","database":1,"timeout":3500,"ssl":true,"ssl_verify":true,"server_name":"example.test","extra_options":{"scan_count":13,"namespace":"namespace2:"}}""";

        var config = Validate(redis);

        AcmeShorthandAssert.SameRedis(JsonNode.Parse(redis)!, config["storage_config"]!["redis"]!);
    }

    [Fact(DisplayName = "Plugin: acme (storage.redis) validate redis namespace: successfully create acme plugin with legacy fields")]
    public void Accepts_legacy_fields()
    {
        var config = Validate("""{"host":"localhost","port":6379,"auth":"test","database":1,"timeout":3500,"ssl":true,"ssl_verify":true,"ssl_server_name":"example.test","scan_count":13,"namespace":"namespace2:"}""");

        var redis = config["storage_config"]!["redis"]!;
        Assert.Equal("test", redis["password"]!.GetValue<string>());
        Assert.Equal("example.test", redis["server_name"]!.GetValue<string>());
        Assert.Equal(13, redis["extra_options"]!["scan_count"]!.GetValue<double>());
        Assert.Equal("namespace2:", redis["extra_options"]!["namespace"]!.GetValue<string>());
    }

    [Theory(DisplayName = "Plugin: acme (storage.redis) validate redis namespace: fail to create acme plugin with invalid namespace")]
    [MemberData(nameof(ReservedWords))]
    public void Rejects_reserved_namespace(string word)
    {
        var result = PluginConfigValidator.Validate(_definition, Config($$$"""{"host":"localhost","port":6379,"extra_options":{"namespace":"{{{word}}}"}}"""));

        Assert.False(result.IsValid);
        Assert.Contains("namespace can't be prefixed with reserved word: " + word, RawJson.Of(result.Errors!.ToJson()), StringComparison.Ordinal);
    }

    private static JsonNode Validate(string redis)
    {
        var result = PluginConfigValidator.Validate(_definition, Config(redis));
        Assert.True(result.IsValid, RawJson.Of(result.Errors?.ToJson()));
        return result.Entity!["config"]!;
    }

    private static string Config(string redis) =>
        $$$"""{"account_email":"test@test.com","api_uri":"https://api.acme.org","storage":"redis","preferred_chain":"test","storage_config":{"redis":{{{redis}}}}}""";
}
