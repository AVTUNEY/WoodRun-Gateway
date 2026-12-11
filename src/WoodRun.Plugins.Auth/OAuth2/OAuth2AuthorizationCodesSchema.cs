using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Auth.OAuth2;

internal static class OAuth2AuthorizationCodesSchema
{
    public const string Name = "oauth2_authorization_codes";
    public const string CodeField = "code";

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        PrimaryKey = ["id"],
        Ttl = true,
        Workspaceable = true,
        GenerateAdminApi = false,
        DbExport = false,
        Fields =
        [
            CommonTypedefs.Uuid with { Name = "id" },
            CommonTypedefs.AutoTimestampSeconds with { Name = "created_at" },
            new FieldDefinition { Name = "service", Type = FieldType.Foreign, Reference = "services", Default = Literal.Null, OnDelete = "cascade" },
            new FieldDefinition { Name = "credential", Type = FieldType.Foreign, Reference = OAuth2CredentialsSchema.Name, Required = true, OnDelete = "cascade" },
            new FieldDefinition { Name = CodeField, Type = FieldType.String, Required = false, Unique = true, Auto = true },
            new FieldDefinition { Name = "authenticated_userid", Type = FieldType.String, Required = false },
            new FieldDefinition { Name = "scope", Type = FieldType.String },
            new FieldDefinition { Name = "challenge", Type = FieldType.String, Required = false },
            new FieldDefinition { Name = "challenge_method", Type = FieldType.String, Required = false, OneOf = ["S256"] },
            new FieldDefinition { Name = "plugin", Type = FieldType.Foreign, Reference = "plugins", Default = Literal.Null, OnDelete = "cascade" },
        ],
    };
}
