using System.Text;

namespace WoodRun.Plugins.Traffic.Redirect;

internal static class RedirectLocation
{
    public static string WithIncomingPath(Uri location, string path, string query)
    {
        var href = new StringBuilder()
            .Append(location.Scheme).Append("://");
        if (location.UserInfo.Length > 0)
        {
            href.Append(location.UserInfo).Append('@');
        }

        href.Append(location.Host);
        if (!location.IsDefaultPort)
        {
            href.Append(':').Append(location.Port);
        }

        Encode(href, path, static value => value is (byte)'?' or (byte)'`' or (byte)'{' or (byte)'}' || IsQueryEncoded(value));
        if (query.Length > 0)
        {
            Encode(href.Append('?'), query, static value => value == (byte)'\'' || IsQueryEncoded(value));
        }

        return href.Append(location.Fragment).ToString();
    }

    private static void Encode(StringBuilder output, string text, Func<byte, bool> encoded)
    {
        foreach (var value in Encoding.UTF8.GetBytes(text))
        {
            if (encoded(value))
            {
                output.Append('%').Append(value.ToString("X2", System.Globalization.CultureInfo.InvariantCulture));
                continue;
            }

            output.Append((char)value);
        }
    }

    private static bool IsQueryEncoded(byte value) =>
        value is <= 0x20 or > 0x7E or (byte)'"' or (byte)'#' or (byte)'<' or (byte)'>';
}
