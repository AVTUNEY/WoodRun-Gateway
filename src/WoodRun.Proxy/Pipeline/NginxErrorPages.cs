using System.Collections.Frozen;

namespace WoodRun.Proxy.Pipeline;

internal static class NginxErrorPages
{
    private static readonly FrozenSet<int> _handled = new[] { 400, 404, 405, 408, 411, 412, 413, 414, 417, 494, 500, 502, 503, 504 }.ToFrozenSet();

    public static bool Handles(int status) => _handled.Contains(status);
}
