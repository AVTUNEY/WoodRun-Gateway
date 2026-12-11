using WoodRun.Core.Patterns;

namespace WoodRun.Plugins.Traffic.Cors;

internal sealed record CorsOrigin(string? Domain, CompatRegex? Regex, bool ByHost)
{
    public bool Matches(NormalizedOrigin origin) => Regex is null
        ? origin.Domain == Domain
        : Regex.IsMatch(ByHost ? origin.Host : origin.Domain);
}
