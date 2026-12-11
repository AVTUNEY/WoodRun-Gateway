using System.Text.RegularExpressions;

namespace WoodRun.Core.Tools;

public static partial class HttpTokens
{
    public const string NoHeaderName = "no header name provided";
    public const string NoToken = "no token provided";
    public const string InvalidTokenCharacters =
        "contains one or more invalid characters. ASCII control characters (0-31;127), space, tab and the characters ()<>@,;:\\\"/?={}[] are not allowed.";

    private const string BadHeaderNamePrefix = "bad header name '";
    private const string BadHeaderNameSuffix = "', allowed characters are A-Z, a-z, 0-9, '_', and '-'";

    public static string? FindHeaderNameError(string? name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return NoHeaderName;
        }

        return HeaderName().IsMatch(name) ? null : BadHeaderNamePrefix + name + BadHeaderNameSuffix;
    }

    public static string? FindTokenError(string? token)
    {
        if (string.IsNullOrEmpty(token))
        {
            return NoToken;
        }

        return ForbiddenTokenCharacter().IsMatch(token) ? InvalidTokenCharacters : null;
    }

    public static string? FindCookieNameError(string? name) => FindTokenError(name);

    [GeneratedRegex("^[a-zA-Z0-9_-]+$", RegexOptions.CultureInvariant)]
    private static partial Regex HeaderName();

    [GeneratedRegex("[\\x00-\\x1F\\x7F-\\uFFFF \\t()<>@,;:\\\\\"/?={}\\[\\]]", RegexOptions.CultureInvariant)]
    private static partial Regex ForbiddenTokenCharacter();
}
