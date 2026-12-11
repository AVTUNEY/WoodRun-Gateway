namespace WoodRun.Core.Entities;

public sealed record Upstream
{
    public required string Id { get; init; }

    public long? CreatedAt { get; init; }

    public required string Name { get; init; }

    public long? UpdatedAt { get; init; }

    public LoadBalancingAlgorithm? Algorithm { get; init; }

    public HashInput? HashOn { get; init; }

    public HashInput? HashFallback { get; init; }

    public string? HashOnHeader { get; init; }

    public string? HashFallbackHeader { get; init; }

    public string? HashOnCookie { get; init; }

    public string? HashOnCookiePath { get; init; }

    public string? HashOnQueryArg { get; init; }

    public string? HashFallbackQueryArg { get; init; }

    public string? HashOnUriCapture { get; init; }

    public string? HashFallbackUriCapture { get; init; }

    public int? Slots { get; init; }

    public required Healthchecks Healthchecks { get; init; }

    public IReadOnlyList<string>? Tags { get; init; }

    public string? HostHeader { get; init; }

    public EntityReference? ClientCertificate { get; init; }

    public bool? UseSrvName { get; init; }
}
