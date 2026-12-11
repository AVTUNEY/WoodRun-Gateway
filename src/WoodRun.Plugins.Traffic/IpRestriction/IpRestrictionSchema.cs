using WoodRun.Schema.Definitions;
using WoodRun.Schema.EntityChecks;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Traffic.IpRestriction;

internal static class IpRestrictionSchema
{
    public const string Name = "ip-restriction";

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        Fields =
        [
            CommonTypedefs.Protocols with { Name = "protocols", Default = Literal.Json("""["http","https","tcp","tls","grpc","grpcs"]""") },
            new FieldDefinition
            {
                Name = "config",
                Type = FieldType.Record,
                Fields =
                [
                    new FieldDefinition { Name = "allow", Type = FieldType.Array, Elements = NetworkTypedefs.IpOrCidr, Description = "List of IPs or CIDR ranges to allow. One of `config.allow` or `config.deny` must be specified." },
                    new FieldDefinition { Name = "deny", Type = FieldType.Array, Elements = NetworkTypedefs.IpOrCidr, Description = "List of IPs or CIDR ranges to deny. One of `config.allow` or `config.deny` must be specified." },
                    new FieldDefinition { Name = "status", Type = FieldType.Number, Required = false, Description = "The HTTP status of the requests that will be rejected by the plugin." },
                    new FieldDefinition { Name = "message", Type = FieldType.String, Required = false, Description = "The message to send as a response body to rejected requests." },
                ],
            },
        ],
        EntityChecks = [new AtLeastOneOfCheck(["config.allow", "config.deny"])],
    };
}
