namespace WoodRun.Plugins.Traffic.Acme;

internal sealed record AcmeClientOptions
{
    public string? AccountEmail { get; init; }

    public required string AccountKey { get; init; }

    public required string ApiUri { get; init; }

    public string? EabKid { get; init; }

    public string? EabHmacKey { get; init; }

    public string? PreferredChain { get; init; }

    public Func<CancellationToken, Task<bool>>? ChallengeStart { get; init; }
}
