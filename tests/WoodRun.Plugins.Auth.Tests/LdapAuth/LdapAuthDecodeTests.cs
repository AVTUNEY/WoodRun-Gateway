using WoodRun.Plugins.Auth.LdapAuth;

namespace WoodRun.Plugins.Auth.Tests.LdapAuth;

public sealed class LdapAuthDecodeTests
{
    [Fact(DisplayName = "Plugin: ldap-auth (decode) normal integer")]
    public void Normal_integer()
    {
        var error = Asn1Reader.Decode(Convert.FromHexString("020102"), 0, out var offset, out var value);

        Assert.Null(error);
        Assert.Equal(2, value.Number);
        Assert.Equal(3, offset);
    }

    [Fact(DisplayName = "Plugin: ldap-auth (decode) normal enumerated")]
    public void Normal_enumerated()
    {
        var error = Asn1Reader.Decode(Convert.FromHexString("0a0102"), 0, out var offset, out var value);

        Assert.Null(error);
        Assert.Equal(2, value.Number);
        Assert.Equal(3, offset);
    }

    [Fact(DisplayName = "Plugin: ldap-auth (decode) normal octet string")]
    public void Normal_octet_string()
    {
        var error = Asn1Reader.Decode(Convert.FromHexString("040568656c6c6f"), 0, out var offset, out var value);

        Assert.Null(error);
        Assert.Equal("hello", value.Text);
        Assert.Equal(7, offset);
    }

    [Theory(DisplayName = "Plugin: ldap-auth (decode) rejects malformed values")]
    [InlineData("020302", "der with error encoding: 128")]
    [InlineData("02020001", "failed to decode ASN1_INTEGER")]
    [InlineData("0a020001", "failed to decode ASN1_ENUMERATED")]
    [InlineData("130568656c6c6f", "unknown tag type: 19")]
    public void Rejects_malformed_values(string hex, string expected) =>
        Assert.Equal(expected, Asn1Reader.Decode(Convert.FromHexString(hex), 0, out _, out _));

    [Fact(DisplayName = "Plugin: ldap-auth (decode) normal bind response -- success")]
    public void Bind_response_success()
    {
        var error = LdapResultParser.Parse(Convert.FromHexString("02010161070a010004000400"), out var result);

        Assert.Null(error);
        Assert.Equal(1, result.MessageId);
        Assert.Equal(1, result.ProtocolOperation);
        Assert.Equal(0, result.ResultCode);
    }

    [Fact(DisplayName = "Plugin: ldap-auth (decode) normal bind response -- fail")]
    public void Bind_response_failure()
    {
        var error = LdapResultParser.Parse(Convert.FromHexString("02010161070a013104000400"), out var result);

        Assert.Null(error);
        Assert.Equal(1, result.MessageId);
        Assert.Equal(1, result.ProtocolOperation);
        Assert.Equal(49, result.ResultCode);
    }

    [Theory(DisplayName = "Plugin: ldap-auth (decode) abnormal bind response")]
    [InlineData("04010161070a010004000400", "message id should be an integer value")]
    [InlineData("02010161090a010004000400", "der with error encoding: 160")]
    [InlineData("020101610704010004000400", "result code should be an enumerated value")]
    [InlineData("02010161080a01000201010400", "matched dn should be an octet string")]
    [InlineData("02010161080a01000400020101", "diagnostic message should be an octet string")]
    public void Abnormal_bind_response(string hex, string expected) =>
        Assert.Equal(expected, LdapResultParser.Parse(Convert.FromHexString(hex), out _));
}
