namespace WoodRun.Core.Tools;

internal static class InetAddressText
{
    private const int Ipv4Octets = 4;
    private const int MaxOctet = 255;

    public static bool IsIpv4(ReadOnlySpan<char> text)
    {
        var octets = 0;
        var sawDigit = false;
        var current = 0;
        foreach (var character in text)
        {
            if (char.IsAsciiDigit(character))
            {
                var next = (current * 10) + (character - '0');
                if ((sawDigit && current == 0) || next > MaxOctet)
                {
                    return false;
                }

                current = next;
                if (!sawDigit && ++octets > Ipv4Octets)
                {
                    return false;
                }

                sawDigit = true;
            }
            else if (character == '.' && sawDigit && octets < Ipv4Octets)
            {
                current = 0;
                sawDigit = false;
            }
            else
            {
                return false;
            }
        }

        return octets == Ipv4Octets && sawDigit;
    }

    public static bool IsIpv6(ReadOnlySpan<char> text)
    {
        if (text.Length >= 2 && text[0] == '[' && text[^1] == ']')
        {
            text = text[1..^1];
        }

        return Ipv6Scanner.IsValid(text);
    }
}
