using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Schema.Entities.Routes;

internal static class RouteFields
{
    public static FieldDefinition Protocols { get; } = new()
    {
        Name = "protocols",
        Type = FieldType.Set,
        Description = "An array of the protocols this Route should allow.",
        LenMin = 1,
        Required = true,
        Elements = CommonTypedefs.Protocol,
        MutuallyExclusiveSubsets = [["http", "https"], ["tcp", "tls", "udp"], ["tls_passthrough"], ["grpc", "grpcs"]],
        Default = Literal.Json("""["http", "https"]"""),
    };

    public static FieldDefinition HttpsRedirectStatusCode { get; } = new()
    {
        Name = "https_redirect_status_code",
        Type = FieldType.Integer,
        Description = "The status code WoodRun responds with when all properties of a Route match except the protocol",
        OneOf = [426, 301, 302, 307, 308],
        Default = 426,
        Required = true,
    };

    public static FieldDefinition Service { get; } = new()
    {
        Name = "service",
        Type = FieldType.Foreign,
        Reference = "services",
        Description = "The Service this Route is associated to. This is where the Route proxies traffic to.",
    };

    public static FieldDefinition RegexPriority { get; } = new()
    {
        Name = "regex_priority",
        Type = FieldType.Integer,
        Default = 0,
        Description = "A number used to choose which route resolves a given request when several routes match it using regexes simultaneously.",
    };

    public static FieldDefinition PathHandling { get; } = new()
    {
        Name = "path_handling",
        Type = FieldType.String,
        Default = "v0",
        OneOf = ["v0", "v1"],
        Description = "Controls how the Service path, Route path and requested path are combined when sending a request to the upstream.",
    };

    public static FieldDefinition Flag(string name, bool defaultValue, string description) => new()
    {
        Name = name,
        Type = FieldType.Boolean,
        Required = true,
        Default = defaultValue,
        Description = description,
    };
}
