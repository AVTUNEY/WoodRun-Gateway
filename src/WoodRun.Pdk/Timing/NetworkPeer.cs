using System.Globalization;

namespace WoodRun.Pdk.Timing;

internal sealed record NetworkPeer(string? Group, string? Authority, string Destination, bool Datagram)
{
    internal static NetworkPeer Socket(string host, int port, bool datagram, string? group = null) =>
        new(group, null, Address(datagram ? "udp" : "tcp", host, port), datagram);

    internal static NetworkPeer Http(string scheme, string host, int port) =>
        new("external_http", Address(scheme, host, port), Address("tcp", host, port), false);

    private static string Address(string scheme, string host, int port) =>
        string.Create(CultureInfo.InvariantCulture, $"{scheme}://{host}:{port}");
}
