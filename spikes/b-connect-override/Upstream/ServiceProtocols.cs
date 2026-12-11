namespace WoodRun.Spikes.ConnectOverride.Upstream;

internal static class ServiceProtocols
{
    public const string Http = "http";
    public const string Https = "https";
    public const string Grpc = "grpc";
    public const string Grpcs = "grpcs";

    private const int PlainDefaultPort = 80;
    private const int TlsDefaultPort = 443;

    public static bool IsTls(string protocol) => protocol is Https or Grpcs;

    public static bool IsHttp2(string protocol) => protocol is Grpc or Grpcs;

    public static int DefaultPort(string protocol) => IsTls(protocol) ? TlsDefaultPort : PlainDefaultPort;
}
