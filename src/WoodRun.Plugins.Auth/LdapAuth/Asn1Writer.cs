using System.Buffers.Binary;

namespace WoodRun.Plugins.Auth.LdapAuth;

internal static class Asn1Writer
{
    private const int ConstructedFlag = 0x20;
    private const int ClassMask = 0xC0;
    private const int TagMask = 0x1F;
    private const int ShortFormLimit = 0x7F;
    private const int LongFormFlag = 0x80;
    private const int MaximumHeaderLength = 1 + 1 + sizeof(int);
    private const int BitsPerByte = 8;
    private const byte SignBit = 0x80;
    private const byte NegativePadding = 0xFF;

    public static byte[] PutObject(int tag, int objectClass, bool constructed, ReadOnlySpan<byte> data)
    {
        if (data.IsEmpty)
        {
            throw new ArgumentException("invalid object length", nameof(data));
        }

        Span<byte> header = stackalloc byte[MaximumHeaderLength];
        header[0] = (byte)((constructed ? ConstructedFlag : 0) | (objectClass & ClassMask) | (tag & TagMask));
        var written = 1 + WriteLength(data.Length, header[1..]);
        var terminator = header[..written].IndexOf((byte)0);
        var kept = terminator < 0 ? written : terminator;
        return [.. header[..kept], .. data];
    }

    public static byte[] EncodeInteger(long value) => EncodeSigned(Asn1Tags.Integer, value);

    public static byte[] EncodeEnumerated(long value) => EncodeSigned(Asn1Tags.Enumerated, value);

    public static byte[] EncodeOctetString(ReadOnlySpan<byte> value) => Encode(Asn1Tags.OctetString, value);

    public static byte[] EncodeSequence(ReadOnlySpan<byte> value) => PutObject(Asn1Tags.Sequence, Asn1Classes.Universal, constructed: true, value);

    private static byte[] EncodeSigned(int tag, long value)
    {
        Span<byte> content = stackalloc byte[sizeof(long)];
        BinaryPrimitives.WriteInt64BigEndian(content, value);
        var start = 0;
        while (start < content.Length - 1 && IsRedundant(content[start], content[start + 1]))
        {
            start++;
        }

        return Encode(tag, content[start..]);
    }

    private static bool IsRedundant(byte leading, byte next) =>
        (leading == 0 && (next & SignBit) == 0) || (leading == NegativePadding && (next & SignBit) != 0);

    private static byte[] Encode(int tag, ReadOnlySpan<byte> content)
    {
        Span<byte> header = stackalloc byte[MaximumHeaderLength];
        header[0] = (byte)tag;
        var written = 1 + WriteLength(content.Length, header[1..]);
        return [.. header[..written], .. content];
    }

    private static int WriteLength(int length, Span<byte> destination)
    {
        if (length <= ShortFormLimit)
        {
            destination[0] = (byte)length;
            return 1;
        }

        var count = ((sizeof(int) * BitsPerByte) - int.LeadingZeroCount(length) + BitsPerByte - 1) / BitsPerByte;
        destination[0] = (byte)(LongFormFlag | count);
        for (var index = count; index > 0; index--)
        {
            destination[index] = (byte)(length >> ((count - index) * BitsPerByte));
        }

        return count + 1;
    }
}
