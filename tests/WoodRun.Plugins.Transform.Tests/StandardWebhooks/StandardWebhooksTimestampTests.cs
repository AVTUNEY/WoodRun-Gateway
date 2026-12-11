using WoodRun.Plugins.Transform.StandardWebhooks;

namespace WoodRun.Plugins.Transform.Tests.StandardWebhooks;

public sealed class StandardWebhooksTimestampTests
{
    [Theory]
    [InlineData("1765368000", "1765368000")]
    [InlineData(" 1765368000\t", "1765368000")]
    [InlineData("+1765368000", "1765368000")]
    [InlineData("01765368000", "1765368000")]
    [InlineData("1765368000.5", "1765368000.5")]
    [InlineData("1765368000.", "1765368000")]
    [InlineData("1.765368e9", "1765368000")]
    [InlineData("0x10", "16")]
    [InlineData("0X1p4", "16")]
    [InlineData("0x.8", "0.5")]
    [InlineData("-5", "-5")]
    [InlineData("-0", "-0")]
    [InlineData("1e400", "inf")]
    [InlineData("inf", "inf")]
    [InlineData("-Infinity", "-inf")]
    [InlineData("NaN", "-nan")]
    [InlineData("-nan", "-nan")]
    [InlineData("123456789012345678", "1.2345678901235e+17")]
    public void Parses_and_formats_like_lua_tonumber_and_tostring(string header, string expected) =>
        Assert.Equal(expected, Text(StandardWebhooksTimestamp.Parse(header)));

    [Theory]
    [InlineData("")]
    [InlineData("XYZ")]
    [InlineData("12abc")]
    [InlineData("1e")]
    [InlineData(".")]
    [InlineData("0x")]
    [InlineData("- 5")]
    [InlineData("--5")]
    [InlineData("1 2")]
    [InlineData("infinit")]
    public void Falls_back_to_zero_when_not_a_number(string header) =>
        Assert.Equal(0, StandardWebhooksTimestamp.Parse(header));

    private static string Text(double value)
    {
        Span<char> buffer = stackalloc char[StandardWebhooksTimestamp.MaximumTextLength];
        var written = StandardWebhooksTimestamp.Format(value, buffer);
        return buffer[..written].ToString();
    }
}
