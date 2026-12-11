namespace WoodRun.Configuration.Network;

internal sealed record ParsedUrl
{
    public string? Scheme { get; init; }

    public string? Authority { get; init; }

    public string? Host { get; init; }

    public string? Port { get; init; }

    public string? Fragment { get; init; }

    public string? Query { get; init; }

    public string? Parameters { get; init; }

    public string? Path { get; init; }
}
