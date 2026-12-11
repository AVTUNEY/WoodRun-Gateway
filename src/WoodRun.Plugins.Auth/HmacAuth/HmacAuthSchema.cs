using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Auth.HmacAuth;

internal static class HmacAuthSchema
{
    public const string Name = "hmac-auth";

    public static IReadOnlyList<string> Algorithms { get; } = ["hmac-sha1", "hmac-sha256", "hmac-sha384", "hmac-sha512"];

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
                    Flag("hide_credentials", "An optional boolean value telling the plugin to show or hide the credential from the upstream service."),
                    new FieldDefinition { Name = "clock_skew", Type = FieldType.Number, Default = 300, Gt = 0, Description = "Clock skew in seconds to prevent replay attacks." },
                    new FieldDefinition { Name = "anonymous", Type = FieldType.String, Description = "An optional string (Consumer UUID or username) value to use as an “anonymous” consumer if authentication fails." },
                    Flag("validate_request_body", "A boolean value telling the plugin to enable body validation."),
                    new FieldDefinition
                    {
                        Name = "enforce_headers",
                        Type = FieldType.Array,
                        Elements = new FieldDefinition { Type = FieldType.String },
                        Default = Literal.Json("[]"),
                        Description = "A list of headers that the client should at least use for HTTP signature creation.",
                    },
                    new FieldDefinition
                    {
                        Name = "algorithms",
                        Type = FieldType.Array,
                        Elements = new FieldDefinition { Type = FieldType.String, OneOf = [.. Algorithms.Select(static algorithm => (Literal)algorithm)] },
                        Default = Literal.Json("""["hmac-sha1","hmac-sha256","hmac-sha384","hmac-sha512"]"""),
                        Description = "A list of HMAC digest algorithms that the user wants to support. Allowed values are `hmac-sha1`, `hmac-sha256`, `hmac-sha384`, and `hmac-sha512`",
                    },
                    new FieldDefinition { Name = "realm", Type = FieldType.String, Required = false, Description = "When authentication fails the plugin sends `WWW-Authenticate` header with `realm` attribute value." },
                ],
            },
        ],
    };

    private static FieldDefinition Flag(string name, string description) =>
        new() { Name = name, Type = FieldType.Boolean, Required = true, Default = false, Description = description };
}
