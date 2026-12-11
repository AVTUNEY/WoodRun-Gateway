using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Auth.KeyAuth;

internal static class KeyAuthSchema
{
    public const string Name = "key-auth";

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
                    new FieldDefinition
                    {
                        Name = "key_names",
                        Type = FieldType.Array,
                        Required = true,
                        Elements = NetworkTypedefs.HeaderName,
                        Default = Literal.Json("""["apikey"]"""),
                        Description = "Describes an array of parameter names where the plugin will look for a key. The key names may only contain [a-z], [A-Z], [0-9], [_] underscore, and [-] hyphen.",
                    },
                    Flag("hide_credentials", false, "An optional boolean value telling the plugin to show or hide the credential from the upstream service. If `true`, the plugin strips the credential from the request."),
                    new FieldDefinition { Name = "anonymous", Type = FieldType.String, Description = "An optional string (consumer UUID or username) value to use as an “anonymous” consumer if authentication fails. If empty (default null), the request will fail with an authentication failure `4xx`." },
                    Flag("key_in_header", true, "If enabled (default), the plugin reads the request header and tries to find the key in it."),
                    Flag("key_in_query", true, "If enabled (default), the plugin reads the query parameter in the request and tries to find the key in it."),
                    Flag("key_in_body", false, "If enabled, the plugin reads the request body. Supported MIME types: `application/www-form-urlencoded`, `application/json`, and `multipart/form-data`."),
                    Flag("run_on_preflight", true, "A boolean value that indicates whether the plugin should run (and try to authenticate) on `OPTIONS` preflight requests. If set to `false`, then `OPTIONS` requests are always allowed."),
                    new FieldDefinition { Name = "realm", Type = FieldType.String, Required = false, Description = "When authentication fails the plugin sends `WWW-Authenticate` header with `realm` attribute value." },
                ],
            },
        ],
    };

    private static FieldDefinition Flag(string name, bool fallback, string description) =>
        new() { Name = name, Type = FieldType.Boolean, Required = true, Default = fallback, Description = description };
}
