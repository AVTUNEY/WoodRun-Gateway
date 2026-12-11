using WoodRun.Plugins.Auth.LdapAuth;
using WoodRun.Plugins.Testing;

namespace WoodRun.Plugins.Auth.Tests.LdapAuth;

public sealed class LdapAuthSchemaTests
{
    private static readonly LdapAuthDefinition _definition = new();

    [Fact(DisplayName = "Plugin: ldap-auth (schema) errors requires ldaps and start_tls to be mutually exclusive")]
    public void Ldaps_and_start_tls_are_mutually_exclusive()
    {
        var result = PluginConfigValidator.Validate(_definition, """{"ldap_host":"none","ldap_port":389,"ldaps":true,"start_tls":true,"base_dn":"ou=users","attribute":"cn"}""");

        Assert.False(result.IsValid);
        Assert.Equal("'ldaps' and 'start_tls' cannot be enabled simultaneously", result.ConfigError("@entity")![0]!.GetValue<string>());
    }

    [Fact(DisplayName = "Plugin: ldap-auth (schema) defaults default port 389 assigned")]
    public void Default_port()
    {
        var result = PluginConfigValidator.Validate(_definition, """{"ldap_host":"example.com","base_dn":"dc=example.com,dc=com","attribute":"cn"}""");

        Assert.Null(result.Errors);
        Assert.Equal(389, result.Entity!["config"]!["ldap_port"]!.GetValue<double>());
    }

    [Fact(DisplayName = "Plugin: ldap-auth (schema) defaults default port override")]
    public void Port_override()
    {
        var result = PluginConfigValidator.Validate(_definition, """{"ldap_host":"example.com","ldap_port":12345,"base_dn":"dc=example.com,dc=com","attribute":"cn"}""");

        Assert.Null(result.Errors);
        Assert.Equal(12345, result.Entity!["config"]!["ldap_port"]!.GetValue<double>());
    }

    [Fact]
    public void Fills_the_remaining_defaults()
    {
        var config = PluginConfigValidator.Validate(_definition, """{"ldap_host":"example.com","base_dn":"dc=example,dc=com","attribute":"cn"}""").Entity!["config"]!;

        Assert.False(config["ldaps"]!.GetValue<bool>());
        Assert.False(config["start_tls"]!.GetValue<bool>());
        Assert.False(config["verify_ldap_host"]!.GetValue<bool>());
        Assert.False(config["hide_credentials"]!.GetValue<bool>());
        Assert.Equal(60, config["cache_ttl"]!.GetValue<double>());
        Assert.Equal(10000, config["timeout"]!.GetValue<double>());
        Assert.Equal(60000, config["keepalive"]!.GetValue<double>());
        Assert.Equal("ldap", config["header_type"]!.GetValue<string>());
        Assert.Null(config["anonymous"]);
        Assert.Null(config["realm"]);
    }

    [Fact]
    public void Requires_host_base_dn_and_attribute()
    {
        var errors = PluginConfigValidator.Validate(_definition, "{}").ConfigError()!;

        Assert.Equal("required field missing", errors["ldap_host"]!.GetValue<string>());
        Assert.Equal("required field missing", errors["base_dn"]!.GetValue<string>());
        Assert.Equal("required field missing", errors["attribute"]!.GetValue<string>());
    }

    [Fact]
    public void Refuses_a_consumer() =>
        Assert.False(PluginConfigValidator.Validate(_definition, """{"ldap_host":"example.com","base_dn":"dc=example,dc=com","attribute":"cn"}""", """{"consumer":{"id":"a3ad71a8-6685-4b03-a101-980a953544f6"}}""").IsValid);

    [Fact]
    public void Has_the_bundled_priority_and_no_entities()
    {
        Assert.Equal(1200, _definition.Priority);
        Assert.Empty(_definition.Entities);
    }
}
