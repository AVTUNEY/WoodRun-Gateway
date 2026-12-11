using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace WoodRun.Plugins.Auth.LdapAuth;

internal sealed class LdapHeaderType
{
    private const string Whitespace = "[\\t\\n\\v\\f\\r ]";
    private const string MissingHeaderType = "bad argument #1 to 'lower' (string expected, got nil)";

    private readonly string? _name;
    private readonly Regex? _pattern;
    private readonly ILogger _logger;

    public LdapHeaderType(string? headerType, ILogger logger)
    {
        _logger = logger;
        _name = headerType is null ? null : LdapAsciiText.Lower(headerType);
        _pattern = _name is null ? null : Compile(_name);
    }

    public bool TryFindEncoded(string header, out ReadOnlySpan<char> encoded)
    {
        encoded = default;
        if (_name is null)
        {
            throw new InvalidOperationException(MissingHeaderType);
        }

        if (_pattern is null)
        {
            LdapAuthLog.HeaderTypeInvalid(_logger, _name);
            return false;
        }

        foreach (var match in _pattern.EnumerateMatches(header))
        {
            encoded = header.AsSpan(match.Index + match.Length);
            return true;
        }

        LdapAuthLog.HeaderTypeNotFound(_logger, _name);
        return false;
    }

    private static Regex? Compile(string name)
    {
        try
        {
            return new Regex(string.Concat("^", Whitespace, "*", name, Whitespace, "+"), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}
