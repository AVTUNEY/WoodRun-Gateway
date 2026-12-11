using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Schema.Entities.Upstreams;

internal static class UpstreamsDefinition
{
    public const string Name = "upstreams";

    private const double MinSlots = 10;
    private const double MaxSlots = 65536;

    private static readonly FieldDefinition _hashInput = new()
    {
        Type = FieldType.String,
        Default = "none",
        OneOf = CommonTypedefs.Literals(["none", "consumer", "ip", "header", "cookie", "path", "query_arg", "uri_capture"]),
    };

    private static readonly FieldDefinition _simpleParameter = new() { Type = FieldType.String, LenMin = 1 };

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        PrimaryKey = ["id"],
        EndpointKey = "name",
        Workspaceable = true,
        Fields = [.. IdentityFields(), .. HashFields(), .. BalancerFields()],
        EntityChecks = UpstreamChecks.All,
        ShorthandFields = UpstreamShorthands.Fields,
    };

    private static IReadOnlyList<FieldDefinition> IdentityFields() =>
    [
        CommonTypedefs.Uuid with { Name = "id" },
        CommonTypedefs.AutoTimestampSeconds with { Name = "created_at" },
        new FieldDefinition
        {
            Name = "name",
            Type = FieldType.String,
            Required = true,
            Unique = true,
            CustomValidator = TextCheck.From(UpstreamNameValidator.FindError),
            Description = "This is a hostname, which must be equal to the host of a Service.",
        },
        CommonTypedefs.AutoTimestampSeconds with { Name = "updated_at" },
        new FieldDefinition
        {
            Name = "algorithm",
            Type = FieldType.String,
            Default = "round-robin",
            OneOf = CommonTypedefs.Literals(["consistent-hashing", "least-connections", "round-robin", "latency"]),
            Description = "Which load balancing algorithm to use.",
        },
    ];

    private static IReadOnlyList<FieldDefinition> HashFields() =>
    [
        _hashInput with { Name = "hash_on" },
        _hashInput with { Name = "hash_fallback" },
        NetworkTypedefs.HeaderName with { Name = "hash_on_header" },
        NetworkTypedefs.HeaderName with { Name = "hash_fallback_header" },
        NetworkTypedefs.CookieName with { Name = "hash_on_cookie", Description = "The cookie name to take the value from as hash input." },
        NetworkTypedefs.Path with { Name = "hash_on_cookie_path", Default = "/" },
        _simpleParameter with { Name = "hash_on_query_arg" },
        _simpleParameter with { Name = "hash_fallback_query_arg" },
        _simpleParameter with { Name = "hash_on_uri_capture" },
        _simpleParameter with { Name = "hash_fallback_uri_capture" },
    ];

    private static IReadOnlyList<FieldDefinition> BalancerFields() =>
    [
        new FieldDefinition
        {
            Name = "slots",
            Type = FieldType.Integer,
            Default = 10000,
            Between = new NumberRange(MinSlots, MaxSlots),
            Description = "The number of slots in the load balancer algorithm.",
        },
        HealthchecksDefinition.Field,
        CommonTypedefs.Tags with { Name = "tags" },
        NetworkTypedefs.HostWithOptionalPort with { Name = "host_header" },
        new FieldDefinition
        {
            Name = "client_certificate",
            Type = FieldType.Foreign,
            Reference = "certificates",
            Description = "If set, the certificate to be used as client certificate while TLS handshaking to the upstream server.",
        },
        new FieldDefinition { Name = "use_srv_name", Type = FieldType.Boolean, Default = false, Description = "If set, the balancer will use SRV hostname." },
    ];
}
