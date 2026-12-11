using WoodRun.Plugins.Auth.Acl;
using WoodRun.Plugins.Testing;

namespace WoodRun.Plugins.Auth.Tests.Acl;

public sealed class AclSchemaTests
{
    private static readonly AclDefinition _definition = new();

    [Theory(DisplayName = "Plugin: ACL (schema) accepts")]
    [InlineData("""{"allow":["admin"]}""")]
    [InlineData("""{"deny":["admin"]}""")]
    public void Accepts_one_list(string config) =>
        Assert.True(PluginConfigValidator.Validate(_definition, config).IsValid);

    [Fact(DisplayName = "Plugin: ACL (schema) should not allow both allow and deny")]
    public void Refuses_both_lists() =>
        Assert.Equal(
            """["exactly one of these fields must be non-empty: 'config.allow', 'config.deny'"]""",
            RawJson.Of(PluginConfigValidator.Validate(_definition, """{"allow":["a"],"deny":["b"]}""").Errors!.ToJson()["@entity"]));

    [Fact(DisplayName = "Plugin: ACL (schema) should require either allow or deny")]
    public void Requires_one_list() =>
        Assert.StartsWith(
            """["exactly one of these fields must be non-empty: 'config.allow', 'config.deny'""",
            RawJson.Of(PluginConfigValidator.Validate(_definition, "{}").Errors!.ToJson()["@entity"]), StringComparison.Ordinal);
}
