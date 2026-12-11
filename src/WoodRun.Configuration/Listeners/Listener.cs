namespace WoodRun.Configuration;

public sealed record Listener
{
    public required string Ip { get; init; }

    public required int Port { get; init; }

    public required string Normalized { get; init; }

    public bool Ssl { get; init; }

    public bool Http2 { get; init; }

    public bool ProxyProtocol { get; init; }

    public bool Deferred { get; init; }

    public bool Bind { get; init; }

    public bool ReusePort { get; init; }

    public bool Udp { get; init; }

    public int? Backlog { get; init; }

    public bool? Ipv6Only { get; init; }

    public string? SoKeepalive { get; init; }
}
