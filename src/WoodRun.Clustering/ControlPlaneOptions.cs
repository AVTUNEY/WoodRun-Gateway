namespace WoodRun.Clustering;

public sealed record ControlPlaneOptions
{
    public required string Version { get; init; }

    public required IReadOnlyDictionary<string, string> Plugins { get; init; }

    public TimeSpan PushDelay { get; init; } = TimeSpan.FromSeconds(5);

    public int MaxPayload { get; init; } = 16777216;
}
