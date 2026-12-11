using WoodRun.Plugins.Auth.BasicAuth;

namespace WoodRun.Plugins.Auth.Tests.BasicAuth;

public sealed class BasicAuthCryptoTests
{
    [Fact(DisplayName = "Plugin: basic-auth (crypto) hashs a credential with consumer_id salt")]
    public void Hashes_with_the_consumer_id_as_salt()
    {
        var value = BasicAuthPasswords.Hash("id123", "pass123");

        Assert.Equal(40, value.Length);
        Assert.Equal(value, BasicAuthPasswords.Hash("id123", "pass123"));
        Assert.Equal("3db9e256c3e59f6145e13c941e18435b353dae26", BasicAuthPasswords.Hash("ad06b77c-0d2f-407a-8d6d-07f272a92d6a", "MI6"));
    }

    [Fact(DisplayName = "Plugin: basic-auth (crypto) substitutes empty string for password equal to nil")]
    public void Missing_password_hashes_like_an_empty_one() =>
        Assert.Equal(BasicAuthPasswords.Hash("id123", null), BasicAuthPasswords.Hash("id123", ""));

    [Theory]
    [InlineData("Basic Ym9iOmRlbW8=", "bob", "demo")]
    [InlineData("Basic Ym9iOmRlbW8", "bob", "demo")]
    [InlineData("  basic   Ym9iOmRlbW8=", "bob", "demo")]
    [InlineData("Bearer x Basic Ym9iOmRlbW8=", "bob", "demo")]
    [InlineData("Basic dXNlcjMyMTpwYXNzd29yZDoxMjM=", "user321", "password:123")]
    [InlineData("Basic Ym9iOg==", "bob", "")]
    public void Parses_credentials(string header, string username, string password) =>
        Assert.Equal((username, password), BasicAuthCredentials.Parse(header));

    [Theory]
    [InlineData("foobar")]
    [InlineData("Basic ZGVtbw==")]
    [InlineData("Basic adXNlcjEyMzpwYXNzd29yZDEyMw==")]
    [InlineData("Basic OmtvbmM=")]
    public void Rejects_malformed_credentials(string header) =>
        Assert.Null(BasicAuthCredentials.Parse(header));
}
