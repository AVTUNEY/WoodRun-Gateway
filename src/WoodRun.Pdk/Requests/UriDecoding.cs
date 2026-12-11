using System.Text;

namespace WoodRun.Pdk.Requests;

public static class UriDecoding
{
    public static string Unescape(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (!text.Contains('%', StringComparison.Ordinal) && !text.Contains('+', StringComparison.Ordinal))
        {
            return text;
        }

        var bytes = new List<byte>(text.Length);
        for (var index = 0; index < text.Length; index++)
        {
            var character = text[index];
            if (character == '+')
            {
                bytes.Add((byte)' ');
            }
            else if (character == '%' && index + 2 < text.Length && IsHex(text[index + 1]) && IsHex(text[index + 2]))
            {
                bytes.Add((byte)Convert.ToInt32(text.Substring(index + 1, 2), 16));
                index += 2;
            }
            else
            {
                bytes.AddRange(Encoding.UTF8.GetBytes(character.ToString()));
            }
        }

        return Encoding.UTF8.GetString([.. bytes]);
    }

    private static bool IsHex(char character) => char.IsAsciiHexDigit(character);
}
