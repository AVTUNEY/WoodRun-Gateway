using System.Text;

namespace WoodRun.Pdk.Requests;

public static class SearchParams
{
    public static IReadOnlyList<KeyValuePair<string, string>> Parse(string query)
    {
        ArgumentNullException.ThrowIfNull(query);
        var pairs = new List<KeyValuePair<string, string>>();
        foreach (var part in query.Split('&'))
        {
            if (part.Length == 0)
            {
                continue;
            }

            var equals = part.IndexOf('=', StringComparison.Ordinal);
            var name = equals < 0 ? part : part[..equals];
            var value = equals < 0 ? "" : part[(equals + 1)..];
            pairs.Add(new(Decode(name), Decode(value)));
        }

        return pairs;
    }

    public static string Serialize(IEnumerable<KeyValuePair<string, string>> pairs)
    {
        ArgumentNullException.ThrowIfNull(pairs);
        var output = new StringBuilder();
        foreach (var (name, value) in pairs)
        {
            if (output.Length > 0)
            {
                output.Append('&');
            }

            Encode(output, name);
            output.Append('=');
            Encode(output, value);
        }

        return output.ToString();
    }

    public static string Remove(string query, string name) =>
        Serialize(Parse(query).Where(pair => pair.Key != name));

    private static string Decode(string text)
    {
        var bytes = new List<byte>(text.Length);
        var raw = Encoding.UTF8.GetBytes(text.Replace('+', ' '));
        for (var index = 0; index < raw.Length; index++)
        {
            if (raw[index] == '%' && index + 2 < raw.Length && IsHex(raw[index + 1]) && IsHex(raw[index + 2]))
            {
                bytes.Add(Convert.ToByte(Encoding.ASCII.GetString(raw, index + 1, 2), 16));
                index += 2;
                continue;
            }

            bytes.Add(raw[index]);
        }

        return Encoding.UTF8.GetString([.. bytes]);
    }

    private static void Encode(StringBuilder output, string text)
    {
        foreach (var value in Encoding.UTF8.GetBytes(text))
        {
            if (value == ' ')
            {
                output.Append('+');
            }
            else if (IsUnreserved(value))
            {
                output.Append((char)value);
            }
            else
            {
                output.Append('%').Append(value.ToString("X2", System.Globalization.CultureInfo.InvariantCulture));
            }
        }
    }

    private static bool IsUnreserved(byte value) =>
        char.IsAsciiLetterOrDigit((char)value) || value is (byte)'*' or (byte)'-' or (byte)'.' or (byte)'_';

    private static bool IsHex(byte value) => char.IsAsciiHexDigit((char)value);
}
