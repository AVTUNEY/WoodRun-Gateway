using System.Text;
using WoodRun.Plugins.Auth.OAuth2;

namespace WoodRun.Plugins.Auth.Tests.OAuth2;

public sealed class OAuth2KdfTests
{
    private const string StaticKey = "$pbkdf2-sha512$i=10000,l=32$YSBsaXR0ZSBiaXQsIGp1c3QgYSBsaXR0bGUgYml0$z6ysNworexAhDELywIDi0ba0B0T7F/MBZ6Ige9lWRYI";

    [Fact(DisplayName = "Plugin: oauth2 (secret) PBKDF sanity test")]
    public void Derives_the_reference_hash() =>
        Assert.Equal(StaticKey, OAuth2Secret.Hash("tofu", Encoding.UTF8.GetBytes("a litte bit, just a little bit")));

    [Fact(DisplayName = "Plugin: oauth2 (secret) PBKDF uses random salt by default")]
    public void Uses_a_random_salt() =>
        Assert.NotEqual(StaticKey, OAuth2Secret.Hash("tofu"));

    [Fact(DisplayName = "Plugin: oauth2 (secret) PBKDF verifies correctly")]
    public void Verifies()
    {
        var derived = OAuth2Secret.Hash("tofu");

        Assert.True(OAuth2Secret.Verify("tofu", derived));
        Assert.True(OAuth2Secret.Verify("tofu", StaticKey));
        Assert.False(OAuth2Secret.Verify("tofu", OAuth2Secret.Hash("bun")));
    }

    [Fact]
    public void Needs_rehash_unless_the_hash_uses_the_current_parameters()
    {
        Assert.False(OAuth2Secret.NeedsRehash(StaticKey));
        Assert.True(OAuth2Secret.NeedsRehash("secret123"));
        Assert.True(OAuth2Secret.NeedsRehash("$pbkdf2-sha256$i=10000,l=32$YSBsaXR0ZSBiaXQ$z6ysNworexAhDELywIDi0ba0B0T7F"));
        Assert.True(OAuth2Secret.NeedsRehash(null));
    }

    [Theory]
    [InlineData("$argon2id$v=19$m=4096,t=1,p=1$c2FsdA$aGFzaA")]
    [InlineData("$2b$12$abcdefghijklmnopqrstuuJ1vHYzJ9RdfJ1lTGgIUUoTMbGyF9cS")]
    [InlineData("$pbkdf2-sha256$i=10000,l=32$YSBsaXR0ZSBiaXQsIGp1c3QgYSBsaXR0bGUgYml0$z6ysNworexAhDELywIDi0ba0B0T7F/MBZ6Ige9lWRYI")]
    [InlineData("$pbkdf2-sha512$i=10000,l=32$YSBsaXR0ZSBiaXQsIGp1c3QgYSBsaXR0bGUgYml0$z6ysNworexAhDELywIDi0ba0B0T7F/MBZ6Ige9lWRYI$extra")]
    public void Rejects_hashes_of_disabled_algorithms_and_other_parameters(string hash) =>
        Assert.False(OAuth2Secret.Verify("tofu", hash));
}
