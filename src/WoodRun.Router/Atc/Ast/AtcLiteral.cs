using System.Net;
using WoodRun.Core.Patterns;

namespace WoodRun.Router.Atc.Ast;

public sealed class AtcLiteral
{
    private AtcLiteral(AtcType type) => Type = type;

    public AtcType Type { get; }

    public string Text { get; private init; } = "";

    public long Number { get; private init; }

    public IPAddress? Address { get; private init; }

    public IPNetwork Network { get; private init; }

    public CompatRegex? Regex { get; private init; }

    public static AtcLiteral FromString(string text) => new(AtcType.Text) { Text = text };

    public static AtcLiteral FromInt(long value) => new(AtcType.Number) { Number = value, Text = value.ToString(System.Globalization.CultureInfo.InvariantCulture) };

    public static AtcLiteral FromAddress(IPAddress address) => new(AtcType.IpAddr) { Address = address, Text = address.ToString() };

    public static AtcLiteral FromNetwork(IPNetwork network) => new(AtcType.IpCidr) { Network = network, Text = network.ToString() };

    public static AtcLiteral FromRegex(string source, CompatRegex regex) => new(AtcType.Regex) { Text = source, Regex = regex };
}
