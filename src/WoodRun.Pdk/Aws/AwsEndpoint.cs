using System.Globalization;

namespace WoodRun.Pdk.Aws;

public sealed record AwsEndpoint(bool Tls, string Host, int Port, string SigningRegion)
{
    private const int HttpsPort = 443;
    private const int HttpPort = 80;

    public string Scheme => Tls ? Uri.UriSchemeHttps : Uri.UriSchemeHttp;

    public string HostHeader => Port == (Tls ? HttpsPort : HttpPort) ? Host : Host + ":" + Port.ToString(CultureInfo.InvariantCulture);

    public static int DefaultPort(bool tls) => tls ? HttpsPort : HttpPort;
}
