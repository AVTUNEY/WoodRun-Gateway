namespace WoodRun.Plugins.Auth.HmacAuth;

internal static class HmacAuthBase64
{
    private const char Padding = '=';
    private const int Invalid = -1;

    public static bool TryDecode(ReadOnlySpan<char> text, Span<byte> destination, out int written)
    {
        written = 0;
        var end = text.IndexOf(Padding);
        var encoded = end < 0 ? text : text[..end];
        var tail = encoded.Length % 4;
        if (tail == 1 || encoded.Length / 4 * 3 + Math.Max(tail - 1, 0) > destination.Length)
        {
            return false;
        }

        for (var index = 0; index < encoded.Length; index += 4)
        {
            if (!TryDecodeQuantum(encoded[index..Math.Min(index + 4, encoded.Length)], destination[written..], out var count))
            {
                written = 0;
                return false;
            }

            written += count;
        }

        return true;
    }

    private static bool TryDecodeQuantum(ReadOnlySpan<char> quantum, Span<byte> destination, out int count)
    {
        Span<int> values = stackalloc int[4];
        count = quantum.Length - 1;
        for (var index = 0; index < quantum.Length; index++)
        {
            values[index] = Value(quantum[index]);
            if (values[index] == Invalid)
            {
                return false;
            }
        }

        destination[0] = (byte)((values[0] << 2) | (values[1] >> 4));
        if (count > 1)
        {
            destination[1] = (byte)((values[1] << 4) | (values[2] >> 2));
        }

        if (count > 2)
        {
            destination[2] = (byte)((values[2] << 6) | values[3]);
        }

        return true;
    }

    private static int Value(char symbol) => symbol switch
    {
        >= 'A' and <= 'Z' => symbol - 'A',
        >= 'a' and <= 'z' => symbol - 'a' + 26,
        >= '0' and <= '9' => symbol - '0' + 52,
        '+' => 62,
        '/' => 63,
        _ => Invalid,
    };
}
