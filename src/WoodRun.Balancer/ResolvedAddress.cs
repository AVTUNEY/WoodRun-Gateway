using System.Net;

namespace WoodRun.Balancer;

public sealed record ResolvedAddress(IPAddress Ip, string IpText, int Port, int Weight);
