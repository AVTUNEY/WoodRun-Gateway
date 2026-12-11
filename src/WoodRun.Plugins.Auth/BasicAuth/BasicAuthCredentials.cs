using System.Text;
using System.Text.RegularExpressions;

namespace WoodRun.Plugins.Auth.BasicAuth;

internal static partial class BasicAuthCredentials
{
    public static (string Username, string Password)? Parse(string? header)
    {
        if (header is null || BasicPrefix().Match(header) is not { Success: true } basic)
        {
            return null;
        }

        if (Decode(basic.Groups[1].Value) is not { } decoded || UserAndPassword().Match(decoded) is not { Success: true } parts)
        {
            return null;
        }

        return (parts.Groups[1].Value, parts.Groups[2].Value);
    }

    private static string? Decode(string encoded)
    {
        var padded = (encoded.Length % 4) switch
        {
            2 => encoded + "==",
            3 => encoded + "=",
            _ => encoded,
        };
        var buffer = new byte[padded.Length];
        return Convert.TryFromBase64String(padded, buffer, out var written) ? Encoding.UTF8.GetString(buffer, 0, written) : null;
    }

    [GeneratedRegex(@"\s*[Bb]asic\s*(.+)", RegexOptions.CultureInvariant)]
    private static partial Regex BasicPrefix();

    [GeneratedRegex("([^:]+):(.*)", RegexOptions.CultureInvariant)]
    private static partial Regex UserAndPassword();
}
