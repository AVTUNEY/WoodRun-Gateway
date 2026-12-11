namespace WoodRun.Router.Atc.Semantics;

public static class AtcFields
{
    public const string Protocol = "net.protocol";
    public const string Sni = "tls.sni";
    public const string Method = "http.method";
    public const string Host = "http.host";
    public const string Path = "http.path";
    public const string PathSegmentsPrefix = "http.path.segments.";
    public const string PathSegmentsLength = "http.path.segments.len";
    public const string HeadersPrefix = "http.headers.";
    public const string QueriesPrefix = "http.queries.";
    public const string SourceIp = "net.src.ip";
    public const string SourcePort = "net.src.port";
    public const string DestinationIp = "net.dst.ip";
    public const string DestinationPort = "net.dst.port";
}
