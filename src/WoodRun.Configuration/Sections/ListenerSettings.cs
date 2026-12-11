using System.Collections.Immutable;

namespace WoodRun.Configuration;

public sealed record ListenerSettings
{
    public required ImmutableArray<Listener> Proxy { get; init; }

    public required ImmutableArray<Listener> Stream { get; init; }

    public required ImmutableArray<Listener> Admin { get; init; }

    public required ImmutableArray<Listener> AdminGui { get; init; }

    public required ImmutableArray<Listener> Status { get; init; }

    public required ImmutableArray<Listener> Cluster { get; init; }

    public bool ProxySslEnabled => Proxy.Any(static listener => listener.Ssl);

    public bool StreamProxySslEnabled => Stream.Any(static listener => listener.Ssl);

    public bool AdminSslEnabled => Admin.Any(static listener => listener.Ssl);

    public bool AdminGuiSslEnabled => AdminGui.Any(static listener => listener.Ssl);

    public bool StatusSslEnabled => Status.Any(static listener => listener.Ssl);
}
