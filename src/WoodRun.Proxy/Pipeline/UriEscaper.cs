using System.Buffers;
using System.Text;

namespace WoodRun.Proxy.Pipeline;

internal static class UriEscaper
{
    private static readonly SearchValues<char> _allowed =
        SearchValues.Create("!#$&'()*+,/:;=?@[]ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_.~%");

    public static string Escape(string uri)
    {
        if (!uri.AsSpan().ContainsAnyExcept(_allowed))
        {
            return uri;
        }

        var builder = new StringBuilder(uri.Length + 16);
        Span<byte> bytes = stackalloc byte[4];
        foreach (var rune in uri.EnumerateRunes())
        {
            if (rune.IsAscii && _allowed.Contains((char)rune.Value))
            {
                builder.Append((char)rune.Value);
                continue;
            }

            var length = rune.EncodeToUtf8(bytes);
            foreach (var value in bytes[..length])
            {
                builder.Append('%').Append(value.ToString("X2", System.Globalization.CultureInfo.InvariantCulture));
            }
        }

        return builder.ToString();
    }
}
