namespace WoodRun.Core.Entities;

public sealed record ActiveHealthcheck
{
    public HealthcheckType? Type { get; init; }

    public double? Timeout { get; init; }

    public int? Concurrency { get; init; }

    public string? HttpPath { get; init; }

    public string? HttpsSni { get; init; }

    public required bool HttpsVerifyCertificate { get; init; }

    public IReadOnlyDictionary<string, IReadOnlyList<string>>? Headers { get; init; }

    public required ActiveHealthy Healthy { get; init; }

    public required ActiveUnhealthy Unhealthy { get; init; }
}
