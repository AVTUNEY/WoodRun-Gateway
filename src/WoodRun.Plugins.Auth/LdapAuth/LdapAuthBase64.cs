namespace WoodRun.Plugins.Auth.LdapAuth;

internal static class LdapAuthBase64
{
    private const int BitsPerCharacter = 6;
    private const int BitsPerByte = 8;
    private const int QuantumLength = 4;
    private const int QuantumBytes = 3;
    private const int ImpossibleRemainder = 1;
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/";
    private const int AsciiLimit = 128;

    private static readonly sbyte[] _values = BuildValues();

    public static int MaximumDecodedLength(int encodedLength) => (encodedLength + QuantumLength - 1) / QuantumLength * QuantumBytes;

    public static bool TryDecode(ReadOnlySpan<char> encoded, Span<byte> destination, out int written)
    {
        written = 0;
        var padding = encoded.IndexOf('=');
        var source = padding < 0 ? encoded : encoded[..padding];
        if (source.Length % QuantumLength == ImpossibleRemainder)
        {
            return false;
        }

        var accumulator = 0;
        var bits = 0;
        foreach (var character in source)
        {
            var value = Value(character);
            if (value < 0)
            {
                written = 0;
                return false;
            }

            accumulator = (accumulator << BitsPerCharacter) | value;
            bits += BitsPerCharacter;
            if (bits >= BitsPerByte)
            {
                bits -= BitsPerByte;
                destination[written++] = (byte)(accumulator >> bits);
                accumulator &= (1 << bits) - 1;
            }
        }

        return true;
    }

    private static int Value(char character) => character < AsciiLimit ? _values[character] : -1;

    private static sbyte[] BuildValues()
    {
        var values = new sbyte[AsciiLimit];
        Array.Fill(values, (sbyte)-1);
        for (var index = 0; index < Alphabet.Length; index++)
        {
            values[Alphabet[index]] = (sbyte)index;
        }

        return values;
    }
}
