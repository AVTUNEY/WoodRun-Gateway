using System.Text.Json;
using WoodRun.Router.Snapshot;

namespace WoodRun.Router.Tests.Snapshot;

internal static class MatchComparison
{
    public static string? Describe(JsonElement expected, RouteMatch? actual)
    {
        if (!expected.TryGetProperty("route", out var route))
        {
            return actual is null ? null : $"expected no match, got {actual.Route.Id}";
        }

        if (actual is null)
        {
            return $"expected {route.GetString()}, got no match";
        }

        var differences = new List<string>();
        Compare(differences, "route", route.GetString(), actual.Route.Id);
        Compare(differences, "service", Text(expected, "service"), actual.Service?.Id);
        Compare(differences, "prefix", Text(expected, "prefix"), actual.Prefix);
        Compare(differences, "upstream_uri", Text(expected, "upstream_uri"), actual.UpstreamUri);
        Compare(differences, "upstream_host", Text(expected, "upstream_host"), actual.UpstreamHost);
        Compare(differences, "upstream_scheme", Text(expected, "upstream_scheme"), actual.UpstreamScheme);
        Compare(differences, "captures", Captures(expected), actual.UriCaptures is null ? null : string.Join(",", actual.UriCaptures.OrderBy(static pair => pair.Key, StringComparer.Ordinal).Select(static pair => pair.Key + "=" + pair.Value)));
        var url = expected.GetProperty("upstream_url");
        Compare(differences, "url.path", Text(url, "path"), actual.UpstreamUrl.Path);
        Compare(differences, "url.type", Text(url, "type"), actual.UpstreamUrl.Type.ToString().ToLowerInvariant());
        return differences.Count == 0 ? null : string.Join("; ", differences);
    }

    private static void Compare(List<string> differences, string name, string? expected, string? actual)
    {
        if (!string.Equals(expected, actual, StringComparison.Ordinal))
        {
            differences.Add($"{name}: expected '{expected}', got '{actual}'");
        }
    }

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static string? Captures(JsonElement expected) =>
        expected.GetProperty("captures") is { ValueKind: JsonValueKind.Object } captures
            ? string.Join(",", captures.EnumerateObject().OrderBy(static property => property.Name, StringComparer.Ordinal).Select(static property => property.Name + "=" + property.Value.GetString()))
            : null;
}
