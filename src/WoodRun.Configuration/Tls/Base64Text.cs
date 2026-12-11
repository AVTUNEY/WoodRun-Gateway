using System.Text;

namespace WoodRun.Configuration.Tls;

internal static class Base64Text
{
    private const char Padding = '=';
    private const string StandardAlphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/";
    private const string UrlAlphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_";
    private const int BitsPerCharacter = 6;
    private const int BitsPerByte = 8;
    private const int BlockLength = 4;
    private const int ByteMask = 0xFF;

    public static string TryDecode(string value) =>
        Decode(value, StandardAlphabet) ?? Decode(value, UrlAlphabet) ?? value;

    public static byte[] ToBytes(string text) => Encoding.Latin1.GetBytes(text);

    private static string? Decode(string value, string alphabet)
    {
        var length = value.IndexOf(Padding, StringComparison.Ordinal);
        var data = length < 0 ? value : value[..length];
        if (data.Length % BlockLength == 1 || data.Any(c => !alphabet.Contains(c, StringComparison.Ordinal)))
        {
            return null;
        }

        var bytes = new List<byte>(data.Length * BitsPerCharacter / BitsPerByte);
        var buffer = 0;
        var bits = 0;
        foreach (var character in data)
        {
            buffer = (buffer << BitsPerCharacter) | alphabet.IndexOf(character, StringComparison.Ordinal);
            bits += BitsPerCharacter;
            if (bits >= BitsPerByte)
            {
                bits -= BitsPerByte;
                bytes.Add((byte)((buffer >> bits) & ByteMask));
            }
        }

        return Encoding.Latin1.GetString([.. bytes]);
    }
}
