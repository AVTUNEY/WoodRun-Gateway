using WoodRun.Schema.Definitions;
using WoodRun.Schema.EntityChecks;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Auth.Jwt;

internal static class JwtSchema
{
    public const string Name = "jwt";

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
                    StringSet("uri_param_names", """["jwt"]""", "A list of querystring parameters that WoodRun will inspect to retrieve JWTs."),
                    StringSet("cookie_names", "[]", "A list of cookie names that WoodRun will inspect to retrieve JWTs."),
                    new FieldDefinition { Name = "key_claim_name", Type = FieldType.String, Default = "iss", Description = "The name of the claim in which the key identifying the secret must be passed. The plugin will attempt to read this claim from the JWT payload and the header, in that order." },
                    new FieldDefinition { Name = "secret_is_base64", Type = FieldType.Boolean, Required = true, Default = false, Description = "If true, the plugin assumes the credential’s secret to be base64 encoded. You will need to create a base64-encoded secret for your Consumer, and sign your JWT with the original secret." },
                    new FieldDefinition
                    {
                        Name = "claims_to_verify",
                        Type = FieldType.Set,
                        Elements = new FieldDefinition { Type = FieldType.String, OneOf = ["exp", "nbf"] },
                        Description = "A list of registered claims (according to RFC 7519) that WoodRun can verify as well. Accepted values: one of exp or nbf.",
                    },
                    new FieldDefinition { Name = "anonymous", Type = FieldType.String, Description = "An optional string (consumer UUID or username) value to use as an “anonymous” consumer if authentication fails." },
                    new FieldDefinition { Name = "run_on_preflight", Type = FieldType.Boolean, Required = true, Default = true, Description = "A boolean value that indicates whether the plugin should run (and try to authenticate) on OPTIONS preflight requests. If set to false, then OPTIONS requests will always be allowed." },
                    new FieldDefinition { Name = "maximum_expiration", Type = FieldType.Number, Default = 0, Between = new NumberRange(0, 31536000), Description = "A value between 0 and 31536000 (365 days) limiting the lifetime of the JWT to maximum_expiration seconds in the future." },
                    StringSet("header_names", """["authorization"]""", "A list of HTTP header names that WoodRun will inspect to retrieve JWTs."),
                    new FieldDefinition { Name = "realm", Type = FieldType.String, Required = false, Description = "When authentication fails the plugin sends `WWW-Authenticate` header with `realm` attribute value." },
                ],
            },
        ],
        EntityChecks =
        [
            new ConditionalCheck
            {
                IfField = "config.maximum_expiration",
                IfMatch = new FieldDefinition { Gt = 0 },
                ThenField = "config.claims_to_verify",
                ThenMatch = new FieldDefinition { Contains = "exp" },
            },
        ],
    };

    private static FieldDefinition StringSet(string name, string fallback, string description) => new()
    {
        Name = name,
        Type = FieldType.Set,
        Elements = new FieldDefinition { Type = FieldType.String },
        Default = Literal.Json(fallback),
        Description = description,
    };
}
