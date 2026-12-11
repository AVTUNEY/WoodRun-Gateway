namespace WoodRun.Plugins.Auth.Session;

internal static class SessionLayout
{
    public const byte CookieType = 1;
    public const int FlagsOffset = 1;
    public const int FlagsSize = 2;
    public const int SidOffset = 3;
    public const int SidSize = 32;
    public const int CreationTimeOffset = 35;
    public const int CreationTimeSize = 5;
    public const int RollingOffsetOffset = 40;
    public const int RollingOffsetSize = 4;
    public const int DataSizeOffset = 44;
    public const int DataSizeSize = 3;
    public const int TagOffset = 47;
    public const int TagSize = 16;
    public const int IdlingOffsetOffset = 63;
    public const int IdlingOffsetSize = 3;
    public const int MacOffset = 66;
    public const int MacSize = 16;
    public const int HeaderSize = 82;
    public const int EncodedHeaderSize = 110;

    public const int FlagStorage = 0x0001;
    public const int FlagForget = 0x0002;
    public const int FlagDeflate = 0x0010;

    public const long MaxCreationTime = (1L << (CreationTimeSize * 8)) - 1;
    public const long MaxRollingOffset = (1L << (RollingOffsetSize * 8)) - 1;
    public const long MaxIdlingOffset = (1L << (IdlingOffsetSize * 8)) - 1;
    public const long MaxDataSize = (1L << (DataSizeSize * 8)) - 1;
    public const long MaxTtl = 34560000;

    public const int MaxCookieSize = 4096;
    public const int MaxCookies = 9;
    public const int MaxCookiesSize = MaxCookies * MaxCookieSize;

    public static long Read(ReadOnlySpan<byte> header, int offset, int size)
    {
        var value = 0L;
        for (var index = size - 1; index >= 0; index--)
        {
            value = (value << 8) | header[offset + index];
        }

        return value;
    }

    public static void Write(Span<byte> header, int offset, int size, long value)
    {
        for (var index = 0; index < size; index++)
        {
            header[offset + index] = (byte)(value & 0xFF);
            value >>= 8;
        }
    }

    public static int Base64Size(int size) => (int)Math.Ceiling(4.0 * size / 3);

    public static int? CookieChunks(int cookieNameSize, long dataSize)
    {
        var spaceNeeded = cookieNameSize + 1 + EncodedHeaderSize + dataSize;
        if (spaceNeeded > MaxCookiesSize)
        {
            return null;
        }

        if (spaceNeeded <= MaxCookieSize)
        {
            return 1;
        }

        for (var chunks = 2; chunks <= MaxCookies; chunks++)
        {
            spaceNeeded += cookieNameSize + 2;
            if (spaceNeeded > MaxCookiesSize)
            {
                return null;
            }

            if (spaceNeeded <= MaxCookieSize * chunks)
            {
                return chunks;
            }
        }

        return null;
    }
}
