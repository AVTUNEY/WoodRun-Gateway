using WoodRun.Core.Tools;
using WoodRun.Schema.Definitions;

namespace WoodRun.Schema.Typedefs;

public static class NetworkTypedefs
{
    public const string EmptySegmentsError = "must not have empty segments";

    public static FieldDefinition Host { get; } = Text(HostValidators.FindHostError, "A string representing a host name, such as example.com.");

    public static FieldDefinition RedisHost { get; } = Text(
        HostValidators.FindHostError,
        "When using the `redis` policy, this property specifies the address to the Redis server.");

    public static FieldDefinition HostWithOptionalPort { get; } = Text(
        HostValidators.FindHostWithOptionalPortError,
        "A string representing a host name with an optional port number, such as example.com or example.com:8080.");

    public static FieldDefinition WildcardHost { get; } = Text(
        HostValidators.FindWildcardHostError,
        "A string representing a wildcard host name, such as *.example.com.");

    public static FieldDefinition Ip { get; } = Text(HostValidators.FindIpError, "A string representing an IP address, such as 192.168.1.1.");

    public static FieldDefinition IpOrCidr { get; } = Text(
        HostValidators.FindIpOrCidrError,
        "A string representing an IP address or CIDR block, such as 192.168.1.1 or 192.168.0.0/16.");

    public static FieldDefinition CidrV4 { get; } = Text(
        HostValidators.FindIpOrCidrV4Error,
        "A string representing a CIDR block for IPv4 addresses, such as 192.168.0.0/16.");

    public static FieldDefinition Cidr => CidrV4;

    public static FieldDefinition Sni { get; } = Text(
        HostValidators.FindSniError,
        "A string representing an SNI (server name indication) value for TLS.");

    public static FieldDefinition RedisServerName { get; } = Text(
        HostValidators.FindSniError,
        "When using the `redis` policy with `redis_ssl` set to `true`, this property specifies the server name for the TLS extension Server Name Indication (SNI).");

    public static FieldDefinition Path { get; } = new()
    {
        Type = FieldType.String,
        StartsWith = "/",
        MatchNone = [new PatternRule(TypedefPatterns.EmptySegments, EmptySegmentsError)],
        CustomValidator = TextCheck.From(PathValidators.FindPathError),
        Description = "A string representing a URL path, such as /path/to/resource. Must start with a forward slash (/) and must not contain empty segments (i.e., two consecutive forward slashes).",
    };

    public static FieldDefinition Url { get; } = Text(
        NameValidators.FindUrlError,
        "A string representing a URL, such as https://example.com/path/to/resource?q=search.");

    public static FieldDefinition CookieName { get; } = Text(HttpTokens.FindCookieNameError, "A string representing an HTTP token defined by RFC 2616.");

    public static FieldDefinition HeaderName { get; } = Text(HttpTokens.FindHeaderNameError, "A string representing an HTTP header name.");

    private static FieldDefinition Text(Func<string, string?> findError, string description) => new()
    {
        Type = FieldType.String,
        CustomValidator = TextCheck.From(findError),
        Description = description,
    };
}
