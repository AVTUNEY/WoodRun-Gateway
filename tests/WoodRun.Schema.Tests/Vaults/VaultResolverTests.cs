using System.Text.Json.Nodes;
using WoodRun.Schema.Entities;
using WoodRun.Schema.Vaults;

namespace WoodRun.Schema.Tests.Vaults;

public sealed class VaultResolverTests
{
    private static readonly Dictionary<string, string> _environment = new(StringComparer.Ordinal)
    {
        ["TEST_SECRETS"] = "test_value",
        ["TEST"] = "",
        ["PREFIXED_TOKEN"] = "from-prefix",
        ["JSON_SECRET"] = """{"user":"ann","count":3}""",
        ["ROTATED"] = "current",
        ["ROTATED_PREVIOUS"] = "previous",
    };

    [Theory(DisplayName = "Vault PDK test get")]
    [InlineData("{vault://env/test_secrets}", "test_value")]
    [InlineData("{vault://env/test}", "")]
    [InlineData("{vault://env/test-secrets}", "test_value")]
    [InlineData("{vault://env/json-secret/user}", "ann")]
    [InlineData("{vault://env/token?prefix=prefixed_}", "from-prefix")]
    [InlineData("{vault://env/rotated#2}", "previous")]
    [InlineData("{vault://secrets/token}", "from-prefix")]
    public void Reads_values_from_the_env_vault(string reference, string expected) =>
        Assert.Equal((expected, (string?)null), Resolver().Resolve(reference));

    [Theory]
    [InlineData("{vault://env/missing}", "could not get value from external vault (no value found)")]
    [InlineData("{vault://nope/token}", "could not find vault (nope)")]
    [InlineData("{vault://env/json-secret/count}", "could not get subfield value: unexpected number value in JSON secret for subfield count")]
    [InlineData("{vault://env/json-secret/absent}", "could not get subfield value: subfield absent not found in JSON secret")]
    public void Explains_why_a_reference_fails(string reference, string expected) =>
        Assert.Equal(((string?)null, expected), Resolver().Resolve(reference));

    [Fact]
    public void The_env_vault_prefix_setting_applies_to_references_by_name()
    {
        var setup = new VaultSetup(new Dictionary<string, IVaultBackend> { ["env"] = new EnvVault(_environment) }, new Dictionary<string, string> { ["vault_env_prefix"] = "prefixed_" });

        Assert.Equal("from-prefix", VaultResolver.WithoutEntities(setup).Resolve("{vault://env/token}").Value);
    }

    [Fact(DisplayName = "Vault PDK update function sets values to empty string on failure")]
    public void Referenceable_fields_get_secrets_and_failures_become_empty()
    {
        var plugins = EntitySchemas.Build().Get("services")!;
        var service = new JsonObject { ["name"] = "s", ["host"] = "{vault://env/test_secrets}", ["tags"] = new JsonArray("{vault://env/test_secrets}") };
        var warnings = new List<string>();

        var resolved = ReferenceResolution.Resolve(plugins, service, Resolver(), warnings.Add);
        var certificate = ReferenceResolution.Resolve(EntitySchemas.Build().Get("certificates")!, new JsonObject { ["cert"] = "{vault://env/missing}", ["key"] = "{vault://env/test_secrets}" }, Resolver(), warnings.Add);

        Assert.Same(service, resolved);
        Assert.Equal("", certificate["cert"]!.GetValue<string>());
        Assert.Equal("test_value", certificate["key"]!.GetValue<string>());
        Assert.Equal("unable to resolve reference {vault://env/missing} (could not get value from external vault (no value found))", Assert.Single(warnings));
    }

    private static VaultResolver Resolver()
    {
        var setup = new VaultSetup(new Dictionary<string, IVaultBackend> { ["env"] = new EnvVault(_environment) }, new Dictionary<string, string>());
        var vault = new JsonObject { ["name"] = "env", ["prefix"] = "secrets", ["config"] = new JsonObject { ["prefix"] = "PREFIXED_" } };
        return VaultResolver.For(setup, [vault]);
    }
}
