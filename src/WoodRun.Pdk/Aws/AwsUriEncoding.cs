using System.Buffers;
using System.Text;
using WoodRun.Pdk.Requests;

namespace WoodRun.Pdk.Aws;

public static class AwsUriEncoding
{
    private static readonly SearchValues<char> _unreserved =
        SearchValues.Create("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-._~");

    private static readonly SearchValues<char> _uriAllowed =
        SearchValues.Create("!#$&'()*+,/:;=?@[]ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_.~%");

    public static string EncodeUnreserved(string text) => Encode(text, _unreserved);

    public static string EscapeUri(string text) => Encode(text, _uriAllowed);

    public static string CanonicalPath(string path)
    {
        var segments = new List<string>();
        var start = path.IndexOf('/', StringComparison.Ordinal);
        while (start >= 0)
        {
            var end = path.IndexOf('/', start + 1);
            var segment = end < 0 ? path[(start + 1)..] : path[(start + 1)..end];
            if (segment is not ("" or "."))
            {
                segments.Add(EncodeUnreserved(UriDecoding.Unescape(segment)));
            }

            start = end;
        }

        if (segments.Count == 0)
        {
            return "/";
        }

        var canonical = "/" + string.Join('/', segments);
        return path.EndsWith('/') ? canonical + "/" : canonical;
    }

    public static string CanonicalQuery(IEnumerable<KeyValuePair<string, string>> query)
    {
        var pairs = new List<string>();
        foreach (var (key, value) in query)
        {
            pairs.Add(EncodeUnreserved(UriDecoding.Unescape(key)) + "=" + EncodeUnreserved(UriDecoding.Unescape(value)));
        }

        pairs.Sort(StringComparer.Ordinal);
        return string.Join('&', pairs);
    }

    public static IReadOnlyList<KeyValuePair<string, string>> ParseQuery(string query)
    {
        var pairs = new List<KeyValuePair<string, string>>();
        foreach (var part in query.Split('&'))
        {
            var equals = part.IndexOf('=', StringComparison.Ordinal);
            var key = equals < 0 ? part : part[..equals];
            if (key.Length > 0)
            {
                pairs.Add(new(key, equals < 0 ? "" : part[(equals + 1)..].Split('=')[0]));
            }
        }

        return pairs;
    }

    public static string EncodeArgs(IEnumerable<KeyValuePair<string, string>> query)
    {
        var parts = new List<string>();
        foreach (var (key, value) in query)
        {
            parts.Add(EncodeUnreserved(key) + "=" + EncodeUnreserved(value));
        }

        return string.Join('&', parts);
    }

    private static string Encode(string text, SearchValues<char> allowed)
    {
        if (!text.AsSpan().ContainsAnyExcept(allowed))
        {
            return text;
        }

        var builder = new StringBuilder(text.Length + 16);
        foreach (var value in Encoding.UTF8.GetBytes(text))
        {
            if (value < 0x80 && allowed.Contains((char)value))
            {
                builder.Append((char)value);
            }
            else
            {
                builder.Append('%').Append(value.ToString("X2", System.Globalization.CultureInfo.InvariantCulture));
            }
        }

        return builder.ToString();
    }
}
