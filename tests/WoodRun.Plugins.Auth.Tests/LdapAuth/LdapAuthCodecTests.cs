using WoodRun.Plugins.Auth.LdapAuth;

namespace WoodRun.Plugins.Auth.Tests.LdapAuth;

public sealed class LdapAuthCodecTests
{
    [Theory]
    [InlineData(0, "020100")]
    [InlineData(3, "020103")]
    [InlineData(127, "02017f")]
    [InlineData(128, "02020080")]
    [InlineData(256, "02020100")]
    [InlineData(-1, "0201ff")]
    [InlineData(-129, "0202ff7f")]
    public void Encodes_minimal_integers(long value, string hex) =>
        Assert.Equal(hex, Convert.ToHexStringLower(Asn1Writer.EncodeInteger(value)));

    [Theory]
    [InlineData("0201ff", -1)]
    [InlineData("0202ff00", -256)]
    [InlineData("0209008000000000000000", -1)]
    public void Decodes_signed_integers(string hex, long expected)
    {
        Assert.Null(Asn1Reader.Decode(Convert.FromHexString(hex), 0, out _, out var value));
        Assert.Equal(expected, value.Number);
    }

    [Theory]
    [InlineData("0200", "failed to decode ASN1_INTEGER")]
    [InlineData("0202ff80", "failed to decode ASN1_INTEGER")]
    [InlineData("2203020101", "failed to decode ASN1_INTEGER")]
    [InlineData("02", "der with error encoding: 128")]
    [InlineData("3080", "unknown tag type: 16")]
    public void Rejects_invalid_encodings(string hex, string expected) =>
        Assert.Equal(expected, Asn1Reader.Decode(Convert.FromHexString(hex), 0, out _, out _));

    [Fact]
    public void Rejects_offsets_past_the_end() =>
        Assert.Equal("invalid offset", Asn1Reader.Decode(Convert.FromHexString("020101"), 3, out _, out _));

    [Fact]
    public void Truncates_octet_strings_at_the_first_zero_byte()
    {
        Assert.Null(Asn1Reader.Decode(Convert.FromHexString("040461006263"), 0, out var offset, out var value));
        Assert.Equal("a", value.Text);
        Assert.Equal(6, offset);
    }

    [Fact]
    public void Encodes_a_bind_request()
    {
        var packet = LdapRequests.Bind(1, "cn=a,dc=b"u8, "secret"u8);

        Assert.Equal("301b02010160160201030409636e3d612c64633d628006736563726574", Convert.ToHexStringLower(packet));
    }

    [Fact]
    public void Encodes_a_start_tls_request() =>
        Assert.Equal("301d02010277188016312e332e362e312e342e312e313436362e3230303337", Convert.ToHexStringLower(LdapRequests.StartTls(2)));

    [Fact]
    public void Truncates_put_object_headers_at_the_first_zero_byte()
    {
        var data = new byte[256];
        data.AsSpan().Fill(0x61);

        Assert.Equal("308201" + Convert.ToHexStringLower(data), Convert.ToHexStringLower(Asn1Writer.EncodeSequence(data)));
    }

    [Fact]
    public void Keeps_long_form_lengths_without_zero_bytes()
    {
        var data = new byte[160];

        Assert.Equal("3081a0", Convert.ToHexStringLower(Asn1Writer.EncodeSequence(data))[..6]);
    }
}
