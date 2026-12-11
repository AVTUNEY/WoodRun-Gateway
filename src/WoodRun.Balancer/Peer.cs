using System.Net;

namespace WoodRun.Balancer;

public readonly record struct Peer(IPAddress Ip, int Port, string? HostHeader, BalancerAddress Address);
