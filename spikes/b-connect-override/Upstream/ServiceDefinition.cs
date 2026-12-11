namespace WoodRun.Spikes.ConnectOverride.Upstream;

internal sealed record ServiceDefinition(string Protocol, string Host, int Port)
{
    public const int DefaultTimeoutMs = 60000;

    public bool PreserveHost { get; init; }

    public bool TlsVerify { get; init; }

    public int ConnectTimeoutMs { get; init; } = DefaultTimeoutMs;

    public int WriteTimeoutMs { get; init; } = DefaultTimeoutMs;

    public int ReadTimeoutMs { get; init; } = DefaultTimeoutMs;
}
