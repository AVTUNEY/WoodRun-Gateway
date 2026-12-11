using System.Text;
using WoodRun.Admin.Paging;

namespace WoodRun.Admin.Tests.Paging;

public sealed class OffsetTokenTests
{
    [Fact]
    public void Encode_ThenDecode_ReturnsTerminatedKey()
    {
        var key = Encoding.UTF8.GetBytes("I|services|ws|id");

        var decoded = OffsetToken.Decode(OffsetToken.Encode(key));

        Assert.NotNull(decoded);
        Assert.Equal([.. key, 0], decoded);
    }

    [Fact]
    public void Encode_DropsPadding() => Assert.DoesNotContain('=', OffsetToken.Encode([1, 2, 3, 4]));

    [Theory]
    [InlineData("!!!")]
    [InlineData("a")]
    [InlineData("ab-c")]
    public void Decode_InvalidBase64_ReturnsNull(string token) => Assert.Null(OffsetToken.Decode(token));
}
