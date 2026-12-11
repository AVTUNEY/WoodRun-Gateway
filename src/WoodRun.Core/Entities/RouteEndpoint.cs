namespace WoodRun.Core.Entities;

public sealed record RouteEndpoint
{
    public string? Ip { get; init; }

    public int? Port { get; init; }
}
