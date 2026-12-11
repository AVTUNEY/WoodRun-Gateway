using System.Net;
using WoodRun.Router.Atc.Ast;

namespace WoodRun.Router.Atc.Runtime;

public readonly record struct AtcValue(AtcType Type, string? Text, long Number, IPAddress? Address)
{
    public static AtcValue FromText(string text) => new(AtcType.Text, text, 0, null);

    public static AtcValue FromNumber(long number) => new(AtcType.Number, null, number, null);

    public static AtcValue FromAddress(IPAddress address) => new(AtcType.IpAddr, null, 0, address);
}
