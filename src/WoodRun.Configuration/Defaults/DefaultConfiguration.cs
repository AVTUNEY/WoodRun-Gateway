using System.Collections.Immutable;
using WoodRun.Configuration.Parsing;

namespace WoodRun.Configuration.Defaults;

internal static class DefaultConfiguration
{
    public const string Unset = "NONE";

    public static ImmutableArray<KeyValuePair<string, string>> Values { get; } = [.. ConfigurationFileParser.Parse(DefaultConfigurationText.Value)];
}
