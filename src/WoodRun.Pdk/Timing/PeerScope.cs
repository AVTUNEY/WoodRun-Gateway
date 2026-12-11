namespace WoodRun.Pdk.Timing;

internal sealed class PeerScope(AsyncLocal<NetworkPeer?> slot, NetworkPeer? previous) : IDisposable
{
    public void Dispose() => slot.Value = previous;
}
