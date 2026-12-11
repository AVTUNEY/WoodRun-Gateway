using System.Collections.Immutable;
using System.Text.RegularExpressions;

namespace WoodRun.Configuration.Validation;

internal static partial class ClusterLabels
{
    private const int MaximumKeyLength = 63;
    private const int MaximumValueLength = 63;
    private const int MaximumCount = 10;
    private const string BasePattern = @"[a-z0-9]([\w\.:-]*[a-z0-9]|)$";
    private const string KeyPattern = "(?!woodrun)(?!konnect)(?!insomnia)(?!mesh)(?!kic)" + BasePattern;
    private const char Separator = ':';

    public static string? Validate(ImmutableArray<string> labels)
    {
        if (labels.Length > MaximumCount)
        {
            return $"labels validation failed: count exceeded {MaximumCount} max elements";
        }

        foreach (var label in labels)
        {
            var separator = label.IndexOf(Separator, StringComparison.Ordinal);
            var key = separator < 0 ? string.Empty : label[..separator];
            var value = separator < 0 ? string.Empty : label[(separator + 1)..];
            if (ValidateEntry(key, MaximumKeyLength, KeyPattern, LabelKey()) is { } keyError)
            {
                return "label key validation failed: " + keyError;
            }

            if (ValidateEntry(value, MaximumValueLength, BasePattern, LabelValue()) is { } valueError)
            {
                return "label value validation failed: " + valueError;
            }
        }

        return null;
    }

    private static string? ValidateEntry(string text, int maximumLength, string patternText, Regex pattern)
    {
        if (text.Length == 0 || text.Length > maximumLength)
        {
            return $"{text} must have between 1 and {maximumLength} characters";
        }

        return pattern.IsMatch(text) ? null : $"{text} is invalid. Must match pattern: {patternText}";
    }

    [GeneratedRegex("^" + KeyPattern, RegexOptions.IgnoreCase | RegexOptions.ECMAScript)]
    private static partial Regex LabelKey();

    [GeneratedRegex("^" + BasePattern, RegexOptions.IgnoreCase | RegexOptions.ECMAScript)]
    private static partial Regex LabelValue();
}
