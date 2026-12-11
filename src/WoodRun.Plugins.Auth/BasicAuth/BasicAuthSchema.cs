using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Auth.BasicAuth;

internal static class BasicAuthSchema
{
    public const string Name = "basic-auth";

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
                    new FieldDefinition { Name = "anonymous", Type = FieldType.String, Description = "An optional string (Consumer UUID or username) value to use as an “anonymous” consumer if authentication fails. If empty (default null), the request will fail with an authentication failure `4xx`. Please note that this value must refer to the Consumer `id` or `username` attribute, and **not** its `custom_id`." },
                    new FieldDefinition { Name = "hide_credentials", Type = FieldType.Boolean, Required = true, Default = false, Description = "An optional boolean value telling the plugin to show or hide the credential from the upstream service. If `true`, the plugin will strip the credential from the request (i.e. the `Authorization` header) before proxying it." },
                    new FieldDefinition { Name = "realm", Type = FieldType.String, Required = true, Default = "service", Description = "When authentication fails the plugin sends `WWW-Authenticate` header with `realm` attribute value." },
                ],
            },
        ],
    };
}
