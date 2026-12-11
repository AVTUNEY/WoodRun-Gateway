using System.Globalization;
using System.Net;

namespace WoodRun.Core.Tools;

public readonly record struct IpRange(IPNetwork Network)
{
    public static bool TryParse(string text, out IpRange range)
    {
        ArgumentNullException.ThrowIfNull(text);
        range = default;
        var slash = text.IndexOf('/', StringComparison.Ordinal);
        if (!IPAddress.TryParse(slash < 0 ? text : text[..slash], out var address))
        {
            return false;
        }

        var bits = address.GetAddressBytes().Length * 8;
        var prefix = bits;
        if (slash >= 0 && (!int.TryParse(text[(slash + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out prefix) || prefix > bits))
        {
            return false;
        }

        range = new IpRange(new IPNetwork(Mask(address, prefix), prefix));
        return true;
    }

    public bool Contains(IPAddress? address) =>
        address is not null && address.AddressFamily == Network.BaseAddress.AddressFamily && Network.Contains(address);

    private static IPAddress Mask(IPAddress address, int prefix)
    {
        var bytes = address.GetAddressBytes();
        for (var index = 0; index < bytes.Length; index++)
        {
            var keep = Math.Clamp(prefix - (index * 8), 0, 8);
            bytes[index] &= (byte)(0xFF << (8 - keep));
        }

        return new IPAddress(bytes);
    }
}
