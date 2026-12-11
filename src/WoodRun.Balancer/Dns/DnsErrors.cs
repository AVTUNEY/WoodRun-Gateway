namespace WoodRun.Balancer.Dns;

public static class DnsErrors
{
    public const int CacheOnly = 100;
    public const int Empty = 101;
    public const int NameError = 3;

    public static string Server(int code) => $"dns server error: {code} {ServerText(code)}";

    public static string Client(int code) => $"dns client error: {code} {(code == CacheOnly ? "cache only lookup failed" : "empty record received")}";

    private static string ServerText(int code) => code switch
    {
        1 => "format error",
        2 => "server failure",
        3 => "name error",
        4 => "not implemented",
        5 => "refused",
        _ => "unknown",
    };
}
