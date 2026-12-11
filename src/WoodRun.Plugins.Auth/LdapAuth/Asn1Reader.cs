namespace WoodRun.Plugins.Auth.LdapAuth;

internal static class Asn1Reader
{
    private const int ErrorFlag = 0x80;
    private const int ConstructedFlag = 0x20;
    private const int IndefiniteFlag = 0x01;
    private const int ClassMask = 0xC0;
    private const int TagMask = 0x1F;
    private const int LongFormFlag = 0x80;
    private const int HighTagContinuation = 0x80;
    private const int HighTagBits = 0x7F;
    private const int HighTagBitCount = 7;
    private const int MaximumLengthBytes = sizeof(long);
    private const int BitsPerByte = 8;
    private const string InvalidOffset = "invalid offset";
    private const string ErrorEncoding = "der with error encoding: ";
    private const string UnknownTag = "unknown tag type: ";

    public static string? ReadHeader(ReadOnlySpan<byte> der, int start, out Asn1Header header)
    {
        header = default;
        if (start < 0 || der.Length <= start)
        {
            return InvalidOffset;
        }

        var flags = GetObject(der[start..], out var tag, out var objectClass, out var length, out var headerLength);
        if ((flags & ErrorFlag) == ErrorFlag)
        {
            return string.Concat(ErrorEncoding, flags.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        header = new Asn1Header(tag, objectClass, (int)length, start + headerLength, headerLength, (flags & ConstructedFlag) == ConstructedFlag);
        return null;
    }

    public static string? Decode(ReadOnlySpan<byte> der, int offset, out int next, out Asn1Value value)
    {
        next = 0;
        value = default;
        var error = ReadHeader(der, offset, out var header);
        if (error is not null)
        {
            return error;
        }

        if (header.Tag is not (Asn1Tags.Integer or Asn1Tags.Enumerated or Asn1Tags.OctetString))
        {
            return string.Concat(UnknownTag, header.Tag.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        next = header.ContentOffset + header.Length;
        return header.Tag switch
        {
            Asn1Tags.Integer => Asn1Primitives.DecodeInteger(der, header, Asn1Primitives.IntegerFailure, out value),
            Asn1Tags.Enumerated => Asn1Primitives.DecodeInteger(der, header, Asn1Primitives.EnumeratedFailure, out value),
            _ => Asn1Primitives.DecodeOctetString(der, header, out value),
        };
    }

    private static int GetObject(ReadOnlySpan<byte> input, out int tag, out int objectClass, out long length, out int consumed)
    {
        tag = 0;
        length = 0;
        consumed = 0;
        long remaining = input.Length;
        var constructed = input[0] & ConstructedFlag;
        objectClass = input[0] & ClassMask;
        var position = 1;
        if (--remaining == 0)
        {
            return ErrorFlag;
        }

        if ((input[0] & TagMask) == TagMask)
        {
            if (!TryReadHighTag(input, ref position, ref remaining, out tag))
            {
                return ErrorFlag;
            }
        }
        else
        {
            tag = input[0] & TagMask;
        }

        if (!TryReadLength(input, ref position, remaining, out length, out var indefinite) || (indefinite && constructed == 0))
        {
            return ErrorFlag;
        }

        consumed = position;
        var flags = constructed;
        if (length > input.Length - position)
        {
            flags |= ErrorFlag;
        }

        return flags | (indefinite ? IndefiniteFlag : 0);
    }

    private static bool TryReadHighTag(ReadOnlySpan<byte> input, ref int position, ref long remaining, out int tag)
    {
        tag = 0;
        long value = 0;
        while ((input[position] & HighTagContinuation) != 0)
        {
            value = (value << HighTagBitCount) | (uint)(input[position++] & HighTagBits);
            if (--remaining == 0 || value > (int.MaxValue >> HighTagBitCount))
            {
                return false;
            }
        }

        value = (value << HighTagBitCount) | (uint)(input[position++] & HighTagBits);
        tag = (int)value;
        return --remaining != 0;
    }

    private static bool TryReadLength(ReadOnlySpan<byte> input, ref int position, long remaining, out long length, out bool indefinite)
    {
        length = 0;
        indefinite = false;
        if (remaining-- < 1)
        {
            return false;
        }

        var first = input[position++];
        if (first == LongFormFlag)
        {
            indefinite = true;
            return true;
        }

        var count = first & ~LongFormFlag;
        if ((first & LongFormFlag) == 0)
        {
            length = count;
            return true;
        }

        return TryReadLongLength(input, ref position, remaining, count, out length);
    }

    private static bool TryReadLongLength(ReadOnlySpan<byte> input, ref int position, long remaining, int count, out long length)
    {
        length = 0;
        if (remaining < count + 1)
        {
            return false;
        }

        while (count > 0 && input[position] == 0)
        {
            position++;
            count--;
        }

        if (count > MaximumLengthBytes)
        {
            return false;
        }

        ulong value = 0;
        for (; count > 0; count--)
        {
            value = (value << BitsPerByte) | input[position++];
        }

        length = (long)value;
        return value <= long.MaxValue;
    }
}
