using WoodRun.Schema.Definitions;
using WoodRun.Schema.EntityChecks;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Schema.Entities.Services;

internal static class ServicesDefinition
{
    public const string Name = "services";

    private const double DefaultTimeout = 60000;
    private const double MaxRetries = 32767;
    private const double MaxVerifyDepth = 64;

    private static readonly FieldDefinition _nonZeroTimeout = new()
    {
        Type = FieldType.Integer,
        Between = new NumberRange(1, CommonTypedefs.MaxTimeout),
        Default = DefaultTimeout,
    };

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        PrimaryKey = ["id"],
        Workspaceable = true,
        EndpointKey = "name",
        Fields = [.. ConnectionFields(), .. TlsFields()],
        EntityChecks = Checks(),
        ShorthandFields = [ServiceUrlShorthand.Field],
    };

    private static IReadOnlyList<FieldDefinition> ConnectionFields() =>
    [
        CommonTypedefs.Uuid with { Name = "id" },
        CommonTypedefs.AutoTimestampSeconds with { Name = "created_at" },
        CommonTypedefs.AutoTimestampSeconds with { Name = "updated_at" },
        CommonTypedefs.Utf8Name with { Name = "name" },
        new FieldDefinition
        {
            Name = "retries",
            Type = FieldType.Integer,
            Default = 5,
            Between = new NumberRange(0, MaxRetries),
            Description = "The number of retries to execute upon failure to proxy.",
        },
        CommonTypedefs.Protocol with { Name = "protocol", Required = true, Default = "http" },
        NetworkTypedefs.Host with { Name = "host", Required = true },
        CommonTypedefs.Port with { Name = "port", Required = true, Default = 80 },
        NetworkTypedefs.Path with { Name = "path" },
        _nonZeroTimeout with { Name = "connect_timeout" },
        _nonZeroTimeout with { Name = "write_timeout" },
        _nonZeroTimeout with { Name = "read_timeout" },
        CommonTypedefs.Tags with { Name = "tags" },
    ];

    private static IReadOnlyList<FieldDefinition> TlsFields() =>
    [
        new FieldDefinition
        {
            Name = "client_certificate",
            Type = FieldType.Foreign,
            Reference = "certificates",
            Description = "Certificate to be used as client certificate while TLS handshaking to the upstream server.",
        },
        new FieldDefinition
        {
            Name = "tls_verify",
            Type = FieldType.Boolean,
            Description = "Whether to enable verification of upstream server TLS certificate. If not set, the global level config `proxy_ssl_verify` will be used.",
        },
        new FieldDefinition
        {
            Name = "tls_verify_depth",
            Type = FieldType.Integer,
            Default = Literal.Null,
            Between = new NumberRange(0, MaxVerifyDepth),
            Description = "Maximum depth of chain while verifying Upstream server's TLS certificate.",
        },
        new FieldDefinition
        {
            Name = "ca_certificates",
            Type = FieldType.Array,
            Elements = new FieldDefinition { Type = FieldType.String, Uuid = true },
            Description = "Array of CA Certificate object UUIDs that are used to build the trust store while verifying upstream server's TLS certificate.",
        },
        new FieldDefinition
        {
            Name = "enabled",
            Type = FieldType.Boolean,
            Required = true,
            Default = true,
            Description = "Whether the Service is active. ",
        },
    ];

    private static IReadOnlyList<EntityCheck> Checks() =>
    [
        NullUnless(new FieldDefinition { OneOf = CommonTypedefs.Literals(["tcp", "tls", "udp", "grpc", "grpcs"]) }, "path"),
        NullUnlessTls("client_certificate"),
        NullUnlessTls("tls_verify"),
        NullUnlessTls("tls_verify_depth"),
        NullUnlessTls("ca_certificates"),
    ];

    private static ConditionalCheck NullUnlessTls(string field) =>
        NullUnless(new FieldDefinition { NotOneOf = CommonTypedefs.Literals(["https", "tls"]) }, field);

    private static ConditionalCheck NullUnless(FieldDefinition protocolMatch, string field) => new()
    {
        IfField = "protocol",
        IfMatch = protocolMatch,
        ThenField = field,
        ThenMatch = new FieldDefinition { Eq = Literal.Null },
    };
}
