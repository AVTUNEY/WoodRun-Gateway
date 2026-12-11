using System.Net;
using System.Net.Sockets;

namespace WoodRun.Router.Atc.Parsing.Literals;

internal static class RustNetworks
{
    private const string AddressPrefix = "couldn't parse address in network: ";
    private const string LengthPrefix = "couldn't parse length in network: ";
    private const string HostPart = "host part of address was not zero";

    public static LiteralResult<IPNetwork> Parse(string text, bool ipv6)
    {
        var slash = text.LastIndexOf('/');
        var address = ipv6 ? RustAddresses.ParseIpv6(text[..slash]) : RustAddresses.ParseIpv4(text[..slash]);
        if (address.Value is null)
        {
            return LiteralResult<IPNetwork>.Fail(AddressPrefix + address.Error);
        }

        var length = RustIntegers.Parse(text[(slash + 1)..], 10, byte.MaxValue);
        if (length.Error is not null)
        {
            return LiteralResult<IPNetwork>.Fail(LengthPrefix + length.Error);
        }

        var maximum = address.Value.AddressFamily == AddressFamily.InterNetworkV6 ? 128 : 32;
        if (length.Value > maximum)
        {
            var family = maximum == 128 ? "Ipv6" : "Ipv4";
            return LiteralResult<IPNetwork>.Fail($"invalid length for network: Network length {length.Value} is too long for {family} (maximum: {maximum})");
        }

        return HasHostBits(address.Value, (int)length.Value)
            ? LiteralResult<IPNetwork>.Fail(HostPart)
            : LiteralResult<IPNetwork>.Ok(new IPNetwork(address.Value, (int)length.Value));
    }

    private static bool HasHostBits(IPAddress address, int length)
    {
        var bytes = address.GetAddressBytes();
        for (var bit = length; bit < bytes.Length * 8; bit++)
        {
            if ((bytes[bit / 8] & (0x80 >> (bit % 8))) != 0)
            {
                return true;
            }
        }

        return false;
    }
}
