using System.Net;

namespace WoodRun.Router.Atc.Parsing.Literals;

internal static class RustAddresses
{
    public const string InvalidIpv4 = "invalid IPv4 address syntax";
    public const string InvalidIpv6 = "invalid IPv6 address syntax";

    private const int Ipv6Groups = 8;
    private const string DoubleColon = "::";

    public static LiteralResult<IPAddress> ParseIpv4(string text)
    {
        var parts = text.Split('.');
        if (parts.Length != 4)
        {
            return LiteralResult<IPAddress>.Fail(InvalidIpv4);
        }

        var bytes = new byte[4];
        for (var index = 0; index < parts.Length; index++)
        {
            var part = parts[index];
            if (part.Length is 0 or > 3 || (part.Length > 1 && part[0] == '0') || !part.All(char.IsAsciiDigit) || int.Parse(part, System.Globalization.CultureInfo.InvariantCulture) > byte.MaxValue)
            {
                return LiteralResult<IPAddress>.Fail(InvalidIpv4);
            }

            bytes[index] = byte.Parse(part, System.Globalization.CultureInfo.InvariantCulture);
        }

        return LiteralResult<IPAddress>.Ok(new IPAddress(bytes));
    }

    public static LiteralResult<IPAddress> ParseIpv6(string text)
    {
        var compressed = text.IndexOf(DoubleColon, StringComparison.Ordinal);
        if (compressed >= 0 && text.IndexOf(DoubleColon, compressed + 1, StringComparison.Ordinal) >= 0)
        {
            return LiteralResult<IPAddress>.Fail(InvalidIpv6);
        }

        var head = compressed < 0 ? Groups(text) : Groups(text[..compressed]);
        var tail = compressed < 0 ? [] : Groups(text[(compressed + 2)..]);
        if (head is null || tail is null)
        {
            return LiteralResult<IPAddress>.Fail(InvalidIpv6);
        }

        var valid = compressed < 0 ? head.Count == Ipv6Groups : head.Count + tail.Count < Ipv6Groups;
        return valid ? LiteralResult<IPAddress>.Ok(Build(head, tail)) : LiteralResult<IPAddress>.Fail(InvalidIpv6);
    }

    private static List<ushort>? Groups(string text)
    {
        if (text.Length == 0)
        {
            return [];
        }

        var groups = new List<ushort>();
        foreach (var part in text.Split(':'))
        {
            if (part.Length is 0 or > 4 || !part.All(char.IsAsciiHexDigit))
            {
                return null;
            }

            groups.Add(ushort.Parse(part, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture));
        }

        return groups;
    }

    private static IPAddress Build(List<ushort> head, List<ushort> tail)
    {
        var groups = new ushort[Ipv6Groups];
        head.CopyTo(groups, 0);
        tail.CopyTo(groups, Ipv6Groups - tail.Count);
        var bytes = new byte[16];
        for (var index = 0; index < Ipv6Groups; index++)
        {
            bytes[index * 2] = (byte)(groups[index] >> 8);
            bytes[(index * 2) + 1] = (byte)groups[index];
        }

        return new IPAddress(bytes);
    }
}
