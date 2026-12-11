using System.Text.RegularExpressions;

namespace WoodRun.Schema.Entities.Routes;

internal static class PcreCompileMessages
{
    private const string Prefix = "pcre2_compile() failed: ";
    private const string PatternPrefix = " in \"";
    private const string PatternSuffix = "\"";

    private static readonly Dictionary<RegexParseError, string> _messages = new()
    {
        [RegexParseError.InsufficientClosingParentheses] = "missing closing parenthesis",
        [RegexParseError.InsufficientOpeningParentheses] = "unmatched closing parenthesis",
        [RegexParseError.UnterminatedBracket] = "missing terminating ] for character class",
        [RegexParseError.ReversedCharacterRange] = "range out of order in character class",
        [RegexParseError.ReversedQuantifierRange] = "numbers out of order in {} quantifier",
        [RegexParseError.QuantifierAfterNothing] = "quantifier does not follow a repeatable item",
        [RegexParseError.NestedQuantifiersNotParenthesized] = "quantifier does not follow a repeatable item",
        [RegexParseError.UnescapedEndingBackslash] = "\\ at end of pattern",
        [RegexParseError.UnrecognizedEscape] = "unrecognized character follows \\",
        [RegexParseError.InvalidGroupingConstruct] = "unrecognized character after (? or (?-",
        [RegexParseError.UndefinedNumberedReference] = "reference to non-existent subpattern",
        [RegexParseError.UndefinedNamedReference] = "reference to non-existent subpattern",
        [RegexParseError.UnterminatedComment] = "missing ) after (?# comment",
        [RegexParseError.InvalidUnicodePropertyEscape] = "unknown property name after \\P or \\p",
        [RegexParseError.UnrecognizedUnicodeProperty] = "unknown property name after \\P or \\p",
        [RegexParseError.QuantifierOrCaptureGroupOutOfRange] = "number too big in {} quantifier",
    };

    public static string? FindCompileError(string pattern)
    {
        try
        {
            _ = new Regex(pattern, RegexOptions.CultureInvariant, Regex.InfiniteMatchTimeout);
            return null;
        }
        catch (RegexParseException exception)
        {
            var message = _messages.GetValueOrDefault(exception.Error, exception.Message);
            return Prefix + message + PatternPrefix + pattern + PatternSuffix;
        }
    }
}
