using System.Text.RegularExpressions;

namespace WoodRun.Core.Patterns;

internal static class RegexFactory
{
    private const RegexOptions LinearOptions = RegexOptions.CultureInvariant | RegexOptions.NonBacktracking;
    private const RegexOptions BacktrackingOptions = RegexOptions.CultureInvariant | RegexOptions.Compiled;

    public static Regex? TryNonBacktracking(string pattern)
    {
        try
        {
            return new Regex(pattern, LinearOptions);
        }
        catch (Exception exception) when (exception is NotSupportedException or ArgumentException)
        {
            return null;
        }
    }

    public static Regex Backtracking(string pattern, TimeSpan timeout) => new(pattern, BacktrackingOptions, timeout);

    public static (Regex? Regex, string? Error) TryBacktracking(string pattern, TimeSpan timeout)
    {
        try
        {
            return (Backtracking(pattern, timeout), null);
        }
        catch (ArgumentException exception)
        {
            return (null, exception.Message);
        }
    }
}
