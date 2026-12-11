using System.Numerics;
using System.Security.Cryptography;

namespace WoodRun.Pdk.Tracing;

public static class TraceIds
{
    public const int TraceIdSize = 16;
    public const int SpanIdSize = 8;

    public static byte[] NewTraceId() => RandomNumberGenerator.GetBytes(TraceIdSize);

    public static byte[] NewSpanId() => RandomNumberGenerator.GetBytes(SpanIdSize);

    public static bool IsHex(ReadOnlySpan<char> text)
    {
        foreach (var character in text)
        {
            if (!char.IsAsciiHexDigit(character))
            {
                return false;
            }
        }

        return true;
    }

    internal static bool AreHex(string[] parts)
    {
        foreach (var part in parts)
        {
            if (part.Length == 0 || !IsHex(part))
            {
                return false;
            }
        }

        return true;
    }

    public static bool IsZero(string hex)
    {
        foreach (var character in hex)
        {
            if (character != '0')
            {
                return false;
            }
        }

        return true;
    }

    public static byte[] FromHex(string hex)
    {
        ArgumentNullException.ThrowIfNull(hex);
        var text = hex.Length % 2 == 0 ? hex : string.Concat("0", hex);
        if (IsHex(text))
        {
            return Convert.FromHexString(text);
        }

        var bytes = new List<byte>(text.Length);
        for (var index = 0; index < text.Length; index++)
        {
            if (index + 1 < text.Length && char.IsAsciiHexDigit(text[index]) && char.IsAsciiHexDigit(text[index + 1]))
            {
                bytes.Add(Convert.ToByte(text.Substring(index, 2), 16));
                index++;
            }
            else
            {
                bytes.Add((byte)text[index]);
            }
        }

        return [.. bytes];
    }

    public static string ToHex(byte[] id) => Convert.ToHexStringLower(id);

    public static byte[] FromDecimal(string digits)
    {
        var value = BigInteger.Parse(digits, System.Globalization.CultureInfo.InvariantCulture);
        return value.IsZero ? [] : value.ToByteArray(isUnsigned: true, isBigEndian: true);
    }

    public static string ToDecimal(byte[] id) =>
        new BigInteger(id, isUnsigned: true, isBigEndian: true).ToString(System.Globalization.CultureInfo.InvariantCulture);

    public static byte[]? ToSize(byte[]? id, int size)
    {
        if (id is null || id.Length == size)
        {
            return id;
        }

        if (id.Length > size)
        {
            return id[^size..];
        }

        var padded = new byte[size];
        id.CopyTo(padded, size - id.Length);
        return padded;
    }
}
