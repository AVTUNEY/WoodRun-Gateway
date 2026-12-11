using System.Text;

namespace WoodRun.Plugins.Transform.GrpcGateway;

internal static class GrpcGatewayByteStrings
{
    public static string From(string text) => Ascii.IsValid(text) ? text : Encoding.Latin1.GetString(Encoding.UTF8.GetBytes(text));
}
