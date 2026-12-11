namespace WoodRun.Core.Tools;

internal sealed class Ipv6Scanner
{
    private const int AddressBytes = 16;
    private const int GroupBytes = 2;
    private const int EmbeddedIpv4Bytes = 4;
    private const int MaxHexDigits = 4;

    private int _written;
    private int _digits;
    private int _compressedAt = -1;

    public static bool IsValid(ReadOnlySpan<char> text)
    {
        if (text.IsEmpty || (text[0] == ':' && (text.Length < 2 || text[1] != ':')))
        {
            return false;
        }

        var scanner = new Ipv6Scanner();
        return scanner.Scan(text, text[0] == ':' ? 1 : 0) && scanner.Finish();
    }

    private bool Scan(ReadOnlySpan<char> text, int start)
    {
        var tokenStart = start;
        for (var position = start; position < text.Length; position++)
        {
            var character = text[position];
            if (char.IsAsciiHexDigit(character))
            {
                if (_digits == MaxHexDigits)
                {
                    return false;
                }

                _digits++;
                continue;
            }

            if (character == ':')
            {
                tokenStart = position + 1;
                if (!AcceptColon(isLast: position + 1 == text.Length))
                {
                    return false;
                }

                continue;
            }

            return character == '.' && AcceptEmbeddedIpv4(text[tokenStart..]);
        }

        return true;
    }

    private bool AcceptColon(bool isLast)
    {
        if (_digits == 0)
        {
            if (_compressedAt >= 0)
            {
                return false;
            }

            _compressedAt = _written;
            return true;
        }

        if (isLast || _written + GroupBytes > AddressBytes)
        {
            return false;
        }

        _written += GroupBytes;
        _digits = 0;
        return true;
    }

    private bool AcceptEmbeddedIpv4(ReadOnlySpan<char> token)
    {
        if (_written + EmbeddedIpv4Bytes > AddressBytes || !InetAddressText.IsIpv4(token))
        {
            return false;
        }

        _written += EmbeddedIpv4Bytes;
        _digits = 0;
        return true;
    }

    private bool Finish()
    {
        var written = _written;
        if (_digits > 0)
        {
            if (written + GroupBytes > AddressBytes)
            {
                return false;
            }

            written += GroupBytes;
        }

        return _compressedAt >= 0 ? written != AddressBytes : written == AddressBytes;
    }
}
