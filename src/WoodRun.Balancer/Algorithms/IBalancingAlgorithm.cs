namespace WoodRun.Balancer.Algorithms;

public interface IBalancingAlgorithm
{
    PeerResult GetPeer(PeerHandle handle, string hashValue);

    void Release(PeerHandle handle)
    {
    }

    void AfterBalance(PeerHandle handle, TimeSpan roundTrip)
    {
    }
}
