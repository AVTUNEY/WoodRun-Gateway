namespace WoodRun.Plugins.Traffic.Acme;

internal sealed record AcmeConfig
{
    public const string DefaultApiUri = "https://acme-v02.api.letsencrypt.org/directory";

    public string AccountEmail { get; init; } = "";

    public AcmeAccountKeyConfig? AccountKey { get; init; }

    public string ApiUri { get; init; } = DefaultApiUri;

    public bool TosAccepted { get; init; }

    public string? EabKid { get; init; }

    public string? EabHmacKey { get; init; }

    public string CertType { get; init; } = "rsa";

    public double RsaKeySize { get; init; } = 4096;

    public double RenewThresholdDays { get; init; } = 14;

    public IReadOnlyList<string>? Domains { get; init; }

    public bool AllowAnyDomain { get; init; }

    public double FailBackoffMinutes { get; init; } = 5;

    public string? Storage { get; init; } = "shm";

    public AcmeStorageConfig StorageConfig { get; init; } = new();

    public string? PreferredChain { get; init; }

    public bool EnableIpv4CommonName { get; init; } = true;
}
