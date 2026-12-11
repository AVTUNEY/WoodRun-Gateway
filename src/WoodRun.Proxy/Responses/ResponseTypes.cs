using System.Globalization;
using System.Text.RegularExpressions;

namespace WoodRun.Proxy.Responses;

internal static partial class ResponseTypes
{
    public static string ForAccept(string? accept)
    {
        var contentType = MimeTypes.Json;
        if (accept is null)
        {
            return contentType;
        }

        var bestQuality = 0.0;
        foreach (var part in accept.Split(','))
        {
            var match = AcceptValue().Match(part.Trim(' ', '\t', '\n', '\r', '\v', '\f'));
            if (!match.Success)
            {
                continue;
            }

            var quality = match.Groups[2].Success && double.TryParse(match.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var q) ? q : 1;
            if (quality > bestQuality)
            {
                bestQuality = quality;
                contentType = MimeTypes.Find(match.Groups[1].Value);
            }
        }

        return contentType;
    }

    [GeneratedRegex("""
        \G((?:[a-z0-9][a-z0-9\-!\#$&^_+.]+|\*)/(?:[a-z0-9][a-z0-9\-!\#$&^_+.]+|\*))
        (?:
          [\ \t\n\r\f\v]*;[\ \t\n\r\f\v]*
          q=(1(?:\.0{0,3}|)|0(?:\.[0-9]{0,3}|))
          |[\ \t\n\r\f\v]*;[\ \t\n\r\f\v]*[a-z0-9][a-z0-9\-!\#$&^_+.]+(?:=[^;]*|)
        )*
        """, RegexOptions.IgnorePatternWhitespace | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AcceptValue();
}
