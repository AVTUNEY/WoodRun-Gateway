namespace WoodRun.Admin.Http;

internal sealed record ResponseHeaderOptions
{
    public const string AdminRequestIdHeader = "X-WoodRun-Admin-Request-ID";
    public const string StatusRequestIdHeader = "X-WoodRun-Status-Request-ID";

    public required string RequestIdHeader { get; init; }

    public required string ServerToken { get; init; }

    public bool Cors { get; init; }

    public IReadOnlyList<string> AllowedOrigins { get; init; } = [];
}
