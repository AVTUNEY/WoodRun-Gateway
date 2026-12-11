using System.Globalization;

namespace WoodRun.Proxy.Connections;

internal sealed class UpstreamTimeoutException(UpstreamTimeoutKind kind, TimeSpan timeout)
    : IOException(string.Create(CultureInfo.InvariantCulture, $"upstream {kind} timed out after {timeout.TotalMilliseconds} ms"))
{
    public UpstreamTimeoutKind Kind => kind;
}
