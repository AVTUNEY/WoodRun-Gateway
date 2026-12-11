using System.Text;

namespace WoodRun.Plugins.Auth.LdapAuth;

internal static class Asn1Primitives
{
    public const string IntegerFailure = "failed to decode ASN1_INTEGER";
    public const string EnumeratedFailure = "failed to decode ASN1_ENUMERATED";

    private const string OctetStringFailure = "failed to decode ASN1_OCTET_STRING";
    private const byte SignBit = 0x80;
    private const byte NegativePadding = 0xFF;
    private const long OutOfRange = -1;
    private const int BitsPerByte = 8;

    public static string? DecodeInteger(ReadOnlySpan<byte> der, Asn1Header header, string failure, out Asn1Value value)
    {
        value = default;
        if (!IsUniversalPrimitive(header))
        {
            return failure;
        }

        var content = der.Slice(header.ContentOffset, header.Length);
        if (content.IsEmpty || HasIllegalPadding(content))
        {
            return failure;
        }

        value = new Asn1Value(ToLong(content), null);
        return null;
    }

    public static string? DecodeOctetString(ReadOnlySpan<byte> der, Asn1Header header, out Asn1Value value)
    {
        value = default;
        if (!IsUniversalPrimitive(header))
        {
            return OctetStringFailure;
        }

        var content = der.Slice(header.ContentOffset, header.Length);
        var terminator = content.IndexOf((byte)0);
        value = new Asn1Value(null, Encoding.UTF8.GetString(terminator < 0 ? content : content[..terminator]));
        return null;
    }

    private static bool IsUniversalPrimitive(Asn1Header header) =>
        header.Class == Asn1Classes.Universal && !header.Constructed;

    private static bool HasIllegalPadding(ReadOnlySpan<byte> content)
    {
        if (content.Length == 1)
        {
            return false;
        }

        var padded = content[0] == 0 || (content[0] == NegativePadding && content[1..].ContainsAnyExcept((byte)0));
        return padded && (content[0] & SignBit) == (content[1] & SignBit);
    }

    private static long ToLong(ReadOnlySpan<byte> content)
    {
        if (content.Length > sizeof(long))
        {
            return OutOfRange;
        }

        long value = (sbyte)content[0];
        foreach (var octet in content[1..])
        {
            value = (value << BitsPerByte) | octet;
        }

        return value;
    }
}
