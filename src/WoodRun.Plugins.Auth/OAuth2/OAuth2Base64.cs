using System.Buffers.Text;

namespace WoodRun.Plugins.Auth.OAuth2;

internal static class OAuth2Base64
{
    private const char Padding = '=';
    private const int QuantumLength = 4;
    private const int InvalidRemainder = 1;

    public static byte[]? Decode(string text)
    {
        var end = text.IndexOf(Padding, StringComparison.Ordinal);
        var data = end < 0 ? text : text[..end];
        if (data.Length % QuantumLength == InvalidRemainder || !IsAlphabet(data))
        {
            return null;
        }

        var padded = data.PadRight(data.Length + ((QuantumLength - (data.Length % QuantumLength)) % QuantumLength), Padding);
        var buffer = new byte[padded.Length];
        return Convert.TryFromBase64String(padded, buffer, out var written) ? buffer[..written] : null;
    }

    public static string Encode(ReadOnlySpan<byte> bytes) => Convert.ToBase64String(bytes).TrimEnd(Padding);

    public static string EncodeUrl(ReadOnlySpan<byte> bytes) => Base64Url.EncodeToString(bytes);

    public static byte[]? DecodeUrl(string text) => Decode(text.Replace('-', '+').Replace('_', '/'));

    private static bool IsAlphabet(string data)
    {
        foreach (var character in data)
        {
            if (!(char.IsAsciiLetterOrDigit(character) || character is '+' or '/'))
            {
                return false;
            }
        }

        return true;
    }
}
