using WoodRun.Core.Entities;

namespace WoodRun.Router.Snapshot;

public sealed record RouteMatch(
    Route Route,
    Service? Service,
    string? Prefix,
    IReadOnlyDictionary<string, string>? UriCaptures,
    UpstreamUrl UpstreamUrl,
    string? UpstreamScheme,
    string? UpstreamHost)
{
    public string UpstreamUri { get; init; } = "/";
}
