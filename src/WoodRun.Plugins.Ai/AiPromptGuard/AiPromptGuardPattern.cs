using WoodRun.Core.Patterns;

namespace WoodRun.Plugins.Ai.AiPromptGuard;

internal sealed record AiPromptGuardPattern(string Source, CompatRegex? Regex, string? Error)
{
    private const string Flags = "jo";

    public static AiPromptGuardPattern Compile(string source)
    {
        var compiled = CompatRegex.Create(source, RegexDialect.Pcre, Flags);
        return new AiPromptGuardPattern(source, compiled.Regex, compiled.Error);
    }
}
