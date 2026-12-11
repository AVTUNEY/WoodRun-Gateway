namespace WoodRun.Balancer;

public readonly record struct PeerResult(Peer? Peer, string? Error)
{
    public static PeerResult Found(Peer peer) => new(peer, null);

    public static PeerResult Failed(string error) => new(null, error);
}
