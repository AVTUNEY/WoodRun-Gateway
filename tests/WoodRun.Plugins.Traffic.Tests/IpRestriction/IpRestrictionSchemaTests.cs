using WoodRun.Plugins.Testing;
using WoodRun.Plugins.Traffic.IpRestriction;

namespace WoodRun.Plugins.Traffic.Tests.IpRestriction;

public sealed class IpRestrictionSchemaTests
{
    private static readonly IpRestrictionDefinition _definition = new();

    [Theory(DisplayName = "Plugin: ip-restriction (schema) accepts")]
    [InlineData("""{"allow":["127.0.0.1/32","127.0.0.2/32"]}""")]
    [InlineData("""{"allow":["127.0.0.1/32","127.0.0.2/32"],"status":403,"message":"Forbidden"}""")]
    [InlineData("""{"allow":["127.0.0.1/8"]}""")]
    [InlineData("""{"deny":["127.0.0.1/32","127.0.0.2/32"]}""")]
    [InlineData("""{"deny":["127.0.0.2/32"],"allow":["127.0.0.1/32"]}""")]
    [InlineData("""{"allow":["::/0","::/1","::/128"]}""")]
    public void Accepts_valid_configs(string config) =>
        Assert.True(PluginConfigValidator.Validate(_definition, config).IsValid);

    [Theory(DisplayName = "Plugin: ip-restriction (schema) should not accept invalid types")]
    [InlineData("allow")]
    [InlineData("deny")]
    public void Rejects_non_arrays(string field) =>
        Assert.Equal("""{"FIELD":"expected an array"}""".Replace("FIELD", field, StringComparison.Ordinal), PluginConfigValidator.Validate(_definition, $$"""{"{{field}}":12}""").ConfigError()!.ToJsonString());

    [Theory(DisplayName = "Plugin: ip-restriction (schema) should not accept invalid IPs")]
    [InlineData("allow")]
    [InlineData("deny")]
    public void Rejects_invalid_addresses(string field)
    {
        Assert.Equal("""["invalid ip or cidr range: 'hello'"]""", RawJson.Of(PluginConfigValidator.Validate(_definition, $$"""{"{{field}}":["hello"]}""").ConfigError(field)));
        Assert.Equal("""[null,null,"invalid ip or cidr range: 'hello'"]""", RawJson.Of(PluginConfigValidator.Validate(_definition, $$"""{"{{field}}":["127.0.0.1/32","127.0.0.2/32","hello"]}""").ConfigError(field)));
    }

    [Fact(DisplayName = "Plugin: ip-restriction (schema) should not accept both empty allow and deny")]
    public void Requires_allow_or_deny()
    {
        var errors = PluginConfigValidator.Validate(_definition, """{"deny":[],"allow":[]}""").Errors!.ToJson();

        Assert.Equal("""["at least one of these fields must be non-empty: 'config.allow', 'config.deny'"]""", RawJson.Of(errors["@entity"]));
    }

    [Theory(DisplayName = "Plugin: ip-restriction (schema) should not accept invalid cidr ranges")]
    [InlineData("""["0.0.0.0/a","0.0.0.0/-1","0.0.0.0/33"]""")]
    [InlineData("""["::/a","::/-1","::/129","::1/a","::1/-1","::1/129"]""")]
    public void Rejects_invalid_ranges(string ranges)
    {
        var errors = PluginConfigValidator.Validate(_definition, $$"""{"allow":{{ranges}}}""").ConfigError("allow")!.AsArray();

        Assert.All(errors, static error => Assert.StartsWith("invalid ip or cidr range: '", error!.GetValue<string>(), StringComparison.Ordinal));
        Assert.Equal(System.Text.Json.Nodes.JsonNode.Parse(ranges)!.AsArray().Count, errors.Count);
    }
}
