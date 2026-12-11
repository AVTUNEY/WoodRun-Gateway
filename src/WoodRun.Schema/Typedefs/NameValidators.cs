using System.Globalization;
using WoodRun.Core.Tools;

namespace WoodRun.Schema.Typedefs;

internal static class NameValidators
{
    private const string InvalidValuePrefix = "invalid value '";
    private const string AsciiNameSuffix = "': it must only contain alphanumeric and '., -, _, ~' characters";
    private const string Utf8NameSuffix = "': the only accepted ascii characters are alphanumerics or ., -, _, and ~";
    private const string InvalidTagPrefix = "invalid tag '";
    private const string TagSuffix = "': expected printable ascii (except `,` and `/`) or valid utf-8 sequences";
    private const string InvalidUtf8Prefix = "invalid utf-8 character sequence detected at position ";
    private const string UrlParseErrorPrefix = "could not parse url. ";
    private const string MissingHost = "missing host in url";
    private const string MissingScheme = "missing scheme in url";

    public static string? FindNameError(string name) =>
        TypedefPatterns.AsciiName.IsFoundIn(name) ? null : InvalidValuePrefix + name + AsciiNameSuffix;

    public static string? FindUtf8Error(string text) =>
        Utf8Text.FindInvalidPosition(text) is { } position
            ? InvalidUtf8Prefix + position.ToString(CultureInfo.InvariantCulture)
            : null;

    public static string? FindTagError(string tag) =>
        FindUtf8Error(tag) ?? (TypedefPatterns.TagText.IsFoundIn(tag) ? null : InvalidTagPrefix + tag + TagSuffix);

    public static string? FindUtf8NameError(string name) =>
        FindUtf8Error(name) ?? (TypedefPatterns.Utf8Name.IsFoundIn(name) ? null : InvalidValuePrefix + name + Utf8NameSuffix);

    public static string? FindUrlError(string url)
    {
        var parsed = SocketUrl.Parse(url);
        if (parsed is null)
        {
            return UrlParseErrorPrefix + SocketUrl.InvalidUrl;
        }

        if (parsed.Host is null)
        {
            return MissingHost;
        }

        return parsed.Scheme is null ? MissingScheme : null;
    }
}
