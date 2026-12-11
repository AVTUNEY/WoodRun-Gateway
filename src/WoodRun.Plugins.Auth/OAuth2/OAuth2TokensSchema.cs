using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Auth.OAuth2;

internal static class OAuth2TokensSchema
{
    public const string Name = "oauth2_tokens";
    public const string AccessTokenField = "access_token";
    public const string RefreshTokenField = "refresh_token";
    public const string Bearer = "bearer";

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        PrimaryKey = ["id"],
        EndpointKey = AccessTokenField,
        CacheKey = [AccessTokenField],
        Ttl = true,
        Workspaceable = true,
        Fields =
        [
            CommonTypedefs.Uuid with { Name = "id" },
            CommonTypedefs.AutoTimestampSeconds with { Name = "created_at" },
            new FieldDefinition { Name = "service", Type = FieldType.Foreign, Reference = "services", Default = Literal.Null, OnDelete = "cascade" },
            new FieldDefinition { Name = "credential", Type = FieldType.Foreign, Reference = OAuth2CredentialsSchema.Name, Required = true, OnDelete = "cascade" },
            new FieldDefinition { Name = "token_type", Type = FieldType.String, Required = true, OneOf = [Bearer], Default = Bearer },
            new FieldDefinition { Name = "expires_in", Type = FieldType.Integer, Required = true },
            new FieldDefinition { Name = AccessTokenField, Type = FieldType.String, Required = false, Unique = true, Auto = true },
            new FieldDefinition { Name = RefreshTokenField, Type = FieldType.String, Required = false, Unique = true },
            new FieldDefinition { Name = "authenticated_userid", Type = FieldType.String, Required = false },
            new FieldDefinition { Name = "scope", Type = FieldType.String },
        ],
    };
}
