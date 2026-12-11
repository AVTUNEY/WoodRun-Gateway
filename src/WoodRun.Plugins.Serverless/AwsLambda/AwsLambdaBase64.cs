namespace WoodRun.Plugins.Serverless.AwsLambda;

internal static class AwsLambdaBase64
{
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/";
    private const int BitsPerCharacter = 6;
    private const int BitsPerByte = 8;
    private const int CharactersPerGroup = 4;

    public static byte[]? Decode(string text)
    {
        var length = 0;
        while (length < text.Length && Alphabet.Contains(text[length], StringComparison.Ordinal))
        {
            length++;
        }

        if (length % CharactersPerGroup == 1)
        {
            return null;
        }

        var output = new byte[length * BitsPerCharacter / BitsPerByte];
        var buffer = 0;
        var bits = 0;
        var written = 0;
        for (var index = 0; index < length; index++)
        {
            buffer = (buffer << BitsPerCharacter) | Alphabet.IndexOf(text[index], StringComparison.Ordinal);
            bits += BitsPerCharacter;
            if (bits >= BitsPerByte)
            {
                bits -= BitsPerByte;
                output[written++] = (byte)(buffer >> bits);
                buffer &= (1 << bits) - 1;
            }
        }

        return output;
    }
}
