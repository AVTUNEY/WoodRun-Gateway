using System.Text.RegularExpressions;
using WoodRun.Schema.Definitions;

namespace WoodRun.Schema.Typedefs;

internal static partial class TypedefPatterns
{
    private const RegexOptions Options = RegexOptions.CultureInvariant;

    public static LuaPattern HttpMethod { get; } = new("^%u+$", UpperCaseWord());

    public static LuaPattern EmptySegments { get; } = new("//", DoubleSlash());

    public static LuaPattern AtMostOneWildcard { get; } = new("^[^*]*%*?[^*]*$", OneWildcard());

    public static LuaPattern LeftmostWildcard { get; } = new("^%*%.", WildcardLabelFirst());

    public static LuaPattern RightmostWildcard { get; } = new("%.%*$", WildcardLabelLast());

    public static LuaPattern NoWildcard { get; } = new("^[^*]*$", WithoutWildcard());

    public static LuaPattern FixedPath { get; } = new("^/", SlashFirst());

    public static LuaPattern RegexPath { get; } = new("^~/", TildeSlashFirst());

    public static LuaPattern VersionNumber { get; } = new("^%d+[%.%d]*$", DottedDigits());

    public static LuaPattern VersionWithBuild { get; } = new("^%d+[%.%d]*%-?.*$", DottedDigitsWithSuffix());

    public static LuaPattern EmptyVersionSegment { get; } = new("%.%.", DoubleDot());

    public static LuaPattern HostHeader { get; } = new("^[Hh][Oo][Ss][Tt]$", HostWord());

    public static LuaPattern Rfc3986Path { get; } = new("^/[%w%.%-%_%~%/%%%:%@%!%$%&%'%(%)%*%+%,%;%=]*$", ReservedPathCharacters());

    public static LuaPattern PercentTriplet { get; } = new("%%%x%x", EncodedTriplet());

    public static LuaPattern StrayPercent { get; } = new("%%.?.?", PercentWithFollowers());

    public static LuaPattern AsciiName { get; } = new("^[%w%.%-%_~]+$", AsciiNameCharacters());

    public static LuaPattern TagText { get; } = new("^[ \\033-\\043\\045\\046\\048-\\126\\128-\\244]+$", TagCharacters());

    public static LuaPattern Utf8Name { get; } = new("^[%w%.%-%_~\\128-\\244]+$", Utf8NameCharacters());

    public static LuaPattern Wildcard { get; } = new("%*", Asterisk());

    [GeneratedRegex(@"^[A-Z]+\z", Options)]
    private static partial Regex UpperCaseWord();

    [GeneratedRegex("//", Options)]
    private static partial Regex DoubleSlash();

    [GeneratedRegex(@"^[^*]*\*?[^*]*\z", Options)]
    private static partial Regex OneWildcard();

    [GeneratedRegex(@"^\*\.", Options)]
    private static partial Regex WildcardLabelFirst();

    [GeneratedRegex(@"\.\*\z", Options)]
    private static partial Regex WildcardLabelLast();

    [GeneratedRegex(@"^[^*]*\z", Options)]
    private static partial Regex WithoutWildcard();

    [GeneratedRegex("^/", Options)]
    private static partial Regex SlashFirst();

    [GeneratedRegex("^~/", Options)]
    private static partial Regex TildeSlashFirst();

    [GeneratedRegex(@"^[0-9]+[.0-9]*\z", Options)]
    private static partial Regex DottedDigits();

    [GeneratedRegex(@"^[0-9]+[.0-9]*-?.*\z", Options | RegexOptions.Singleline)]
    private static partial Regex DottedDigitsWithSuffix();

    [GeneratedRegex(@"\.\.", Options)]
    private static partial Regex DoubleDot();

    [GeneratedRegex(@"^[Hh][Oo][Ss][Tt]\z", Options)]
    private static partial Regex HostWord();

    [GeneratedRegex(@"^/[A-Za-z0-9.\-_~/%:@!$&'()*+,;=]*\z", Options)]
    private static partial Regex ReservedPathCharacters();

    [GeneratedRegex("%[0-9A-Fa-f]{2}", Options)]
    private static partial Regex EncodedTriplet();

    [GeneratedRegex("%.?.?", Options | RegexOptions.Singleline)]
    private static partial Regex PercentWithFollowers();

    [GeneratedRegex(@"^[A-Za-z0-9.\-_~]+\z", Options)]
    private static partial Regex AsciiNameCharacters();

    [GeneratedRegex(@"^[\x20-\x2B\x2D\x2E\x30-\x7E\u0080-￿]+\z", Options)]
    private static partial Regex TagCharacters();

    [GeneratedRegex(@"^[A-Za-z0-9.\-_~\u0080-￿]+\z", Options)]
    private static partial Regex Utf8NameCharacters();

    [GeneratedRegex(@"\*", Options)]
    private static partial Regex Asterisk();
}
