using System.Net;

namespace WoodRun.Proxy.Pipeline;

internal readonly record struct UpstreamTarget(IPEndPoint? Endpoint, string Hostname, int ErrorStatus, string? Error)
{
    public static UpstreamTarget Found(IPEndPoint endpoint, string hostname) => new(endpoint, hostname, 0, null);

    public static UpstreamTarget Failed(int status, string error) => new(null, "", status, error);
}
