using WoodRun.Schema.Definitions;
using WoodRun.Schema.EntityChecks;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Auth.Acl;

internal static class AclSchema
{
    public const string Name = "acl";

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        Fields =
        [
            CommonTypedefs.NoConsumer with { Name = "consumer" },
            CommonTypedefs.ProtocolsHttp with { Name = "protocols" },
            new FieldDefinition
            {
                Name = "config",
                Type = FieldType.Record,
                Fields =
                [
                    Groups("allow", "Arbitrary group names that are allowed to consume the service or route. One of `config.allow` or `config.deny` must be specified."),
                    Groups("deny", "Arbitrary group names that are not allowed to consume the service or route. One of `config.allow` or `config.deny` must be specified."),
                    new FieldDefinition { Name = "hide_groups_header", Type = FieldType.Boolean, Required = true, Default = false, Description = "If enabled (`true`), prevents the `X-Consumer-Groups` header from being sent in the request to the upstream service." },
                    new FieldDefinition { Name = "always_use_authenticated_groups", Type = FieldType.Boolean, Required = true, Default = false, Description = "If enabled (`true`), the authenticated groups will always be used even when an authenticated consumer already exists. If the authenticated groups don't exist, it will fallback to use the groups associated with the consumer. By default the authenticated groups will only be used when there is no consumer or the consumer is anonymous." },
                ],
            },
        ],
        EntityChecks =
        [
            new OnlyOneOfCheck(["config.allow", "config.deny"]),
            new AtLeastOneOfCheck(["config.allow", "config.deny"]),
        ],
    };

    private static FieldDefinition Groups(string name, string description) =>
        new() { Name = name, Type = FieldType.Array, Elements = new FieldDefinition { Type = FieldType.String }, Description = description };
}
