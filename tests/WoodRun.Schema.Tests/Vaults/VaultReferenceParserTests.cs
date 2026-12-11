using WoodRun.Schema.Vaults;

namespace WoodRun.Schema.Tests.Vaults;

public sealed class VaultReferenceParserTests
{
    [Theory(DisplayName = "Vault PDK test is_reference")]
    [InlineData("{vault://x/x}", true)]
    [InlineData("{vault://x/xx}", true)]
    [InlineData("{vault://xx/xx-x}", true)]
    [InlineData("{vault://xxx/xx-x}", true)]
    [InlineData("{vault://;/xx-x}", true)]
    [InlineData("vault:/xx-x}", false)]
    [InlineData("{vault:/xx-x", false)]
    [InlineData("vault:/xx-x", false)]
    [InlineData("{valut:/xx-x}", false)]
    [InlineData("{vault:/xx-x}", false)]
    public void Recognizes_references(string text, bool expected) => Assert.Equal(expected, VaultReferenceParser.IsReference(text));

    [Theory(DisplayName = "Vault PDK test init")]
    [InlineData("{vault://env/test}", "env", "test", null, null)]
    [InlineData("{vault://env/test-secret/test-key}", "env", "test-secret", "test-key", null)]
    [InlineData("{vault://env/test%3Asecret/test%3Akey}", "env", "test:secret", "test:key", null)]
    [InlineData("{vault://env//////test-secret//////test-key}", "env", "test-secret", "test-key", null)]
    [InlineData("{vault://env/test-secret/test-key/}", "env", "test-secret/test-key", null, null)]
    [InlineData("{vault://env//////test-secret//////test-key//////}", "env", "test-secret/test-key", null, null)]
    [InlineData("{vault://env/test#1}", "env", "test", null, 1)]
    public void Parses_name_resource_key_and_version(string text, string name, string resource, string? key, int? version)
    {
        var (reference, error) = VaultReferenceParser.Parse(text);

        Assert.Null(error);
        Assert.Equal(new VaultReference(name, resource, key, null, version), reference);
    }

    [Theory(DisplayName = "Vault PDK test init path with only slashes does not work")]
    [InlineData("{vault://env}", "reference url is missing path [{vault://env}]")]
    [InlineData("{vault://env/}", "reference url has empty path [{vault://env/}]")]
    [InlineData("{vault://env/////}", "reference url has invalid path [{vault://env/////}]")]
    [InlineData("{vault://env/test#x}", "reference url has invalid version [{vault://env/test#x}]")]
    public void Rejects_references_without_a_resource(string text, string expected) => Assert.Equal(expected, VaultReferenceParser.Parse(text).Error);

    [Fact(DisplayName = "Vault PDK test init multiple opts")]
    public void Reads_options_from_the_query()
    {
        var (reference, _) = VaultReferenceParser.Parse("{vault://env/test?opt1=val1&opt2=val2}");

        Assert.Equal("val1", reference!.Config!["opt1"]);
        Assert.Equal("val2", reference.Config["opt2"]);
    }
}
