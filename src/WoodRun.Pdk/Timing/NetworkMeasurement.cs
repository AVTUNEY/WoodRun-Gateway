namespace WoodRun.Pdk.Timing;

internal readonly record struct NetworkMeasurement(NetworkPeer Peer, string? Operation, TimeSpan Elapsed, string? ServerName);
