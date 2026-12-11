using WoodRun.Schema.Definitions;
using WoodRun.Schema.EntityChecks;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Auth.LdapAuth;

internal static class LdapAuthSchema
{
    public const string Name = "ldap-auth";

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
                    NetworkTypedefs.Host with { Name = "ldap_host", Required = true },
                    CommonTypedefs.Port with { Name = "ldap_port", Required = true, Default = 389 },
                    Flag("ldaps", "Set to `true` to connect using the LDAPS protocol (LDAP over TLS).  When `ldaps` is configured, you must use port 636. If the `ldap` setting is enabled, ensure the `start_tls` setting is disabled."),
                    Flag("start_tls", "Set it to `true` to issue StartTLS (Transport Layer Security) extended operation over `ldap` connection. If the `start_tls` setting is enabled, ensure the `ldaps` setting is disabled."),
                    Flag("verify_ldap_host", "Set to `true` to authenticate LDAP server. The server certificate will be verified according to the CA certificates specified by the `lua_ssl_trusted_certificate` directive."),
                    new FieldDefinition { Name = "base_dn", Type = FieldType.String, Required = true, Description = "Base DN as the starting point for the search; e.g., dc=example,dc=com" },
                    new FieldDefinition { Name = "attribute", Type = FieldType.String, Required = true, Description = "Attribute to be used to search the user; e.g. cn" },
                    new FieldDefinition { Name = "cache_ttl", Type = FieldType.Number, Required = true, Default = 60, Description = "Cache expiry time in seconds." },
                    Flag("hide_credentials", "An optional boolean value telling the plugin to hide the credential to the upstream server. It will be removed by WoodRun before proxying the request."),
                    new FieldDefinition { Name = "timeout", Type = FieldType.Number, Default = 10000, Description = "An optional timeout in milliseconds when waiting for connection with LDAP server." },
                    new FieldDefinition { Name = "keepalive", Type = FieldType.Number, Default = 60000, Description = "An optional value in milliseconds that defines how long an idle connection to LDAP server will live before being closed." },
                    new FieldDefinition { Name = "anonymous", Type = FieldType.String, Description = "An optional string (consumer UUID or username) value to use as an “anonymous” consumer if authentication fails. If empty (default null), the request fails with an authentication failure `4xx`." },
                    new FieldDefinition { Name = "header_type", Type = FieldType.String, Default = "ldap", Description = "An optional string to use as part of the Authorization header" },
                    new FieldDefinition { Name = "realm", Type = FieldType.String, Required = false, Description = "When authentication fails the plugin sends `WWW-Authenticate` header with `realm` attribute value." },
                ],
                EntityChecks =
                [
                    new ConditionalCheck
                    {
                        IfField = "ldaps",
                        IfMatch = new FieldDefinition { Eq = true },
                        ThenField = "start_tls",
                        ThenMatch = new FieldDefinition { Eq = false },
                        ThenErr = "'ldaps' and 'start_tls' cannot be enabled simultaneously",
                    },
                ],
            },
        ],
    };

    private static FieldDefinition Flag(string name, string description) =>
        new() { Name = name, Type = FieldType.Boolean, Required = true, Default = false, Description = description };
}
