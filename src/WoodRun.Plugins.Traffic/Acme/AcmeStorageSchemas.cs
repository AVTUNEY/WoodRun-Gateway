using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Traffic.Acme;

internal static class AcmeStorageSchemas
{
    private const string ConsulTokenDescription = "Consul ACL token.";

    public static IReadOnlyList<FieldDefinition> AccountKey { get; } =
    [
        new FieldDefinition { Name = "key_id", Type = FieldType.String, Required = true, Description = "The Key ID." },
        new FieldDefinition { Name = "key_set", Type = FieldType.String, Description = "The ID of the key set to associate the Key ID with." },
    ];

    public static IReadOnlyList<FieldDefinition> StorageConfig { get; } =
    [
        Record(AcmeSchema.ShmStorage, [new FieldDefinition { Name = "shm_name", Type = FieldType.String, Default = "woodrun", Description = "Name of shared memory zone used for WoodRun API gateway storage" }]),
        Record(AcmeSchema.WoodRunStorage, []),
        Record(AcmeSchema.RedisStorage, Redis) with { ShorthandFields = AcmeRedisShorthands.All },
        Record(AcmeSchema.ConsulStorage, Consul),
        Record(AcmeSchema.VaultStorage, Vault),
    ];

    private static IReadOnlyList<FieldDefinition> Redis =>
    [
        .. PluginTypedefs.Redis.Fields!,
        new FieldDefinition
        {
            Name = "extra_options",
            Type = FieldType.Record,
            Description = "Custom ACME Redis options",
            Fields =
            [
                new FieldDefinition { Name = "namespace", Type = FieldType.String, Required = true, Default = "", LenMin = 0, CustomValidator = ValidateNamespace, Description = "A namespace to prepend to all keys stored in Redis." },
                new FieldDefinition { Name = "scan_count", Type = FieldType.Number, Required = false, Default = 10, Description = "The number of keys to return in Redis SCAN calls." },
            ],
        },
    ];

    private static IReadOnlyList<FieldDefinition> Consul =>
    [
        new FieldDefinition { Name = "https", Type = FieldType.Boolean, Default = false, Description = "Boolean representation of https." },
        NetworkTypedefs.Host with { Name = "host" },
        CommonTypedefs.Port with { Name = "port" },
        new FieldDefinition { Name = "kv_path", Type = FieldType.String, Description = "KV prefix path." },
        new FieldDefinition { Name = "timeout", Type = FieldType.Number, Description = "Timeout in milliseconds." },
        new FieldDefinition { Name = "token", Type = FieldType.String, Referenceable = true, Description = ConsulTokenDescription },
    ];

    private static IReadOnlyList<FieldDefinition> Vault =>
    [
        new FieldDefinition { Name = "https", Type = FieldType.Boolean, Default = false, Description = "Boolean representation of https." },
        NetworkTypedefs.Host with { Name = "host" },
        CommonTypedefs.Port with { Name = "port" },
        new FieldDefinition { Name = "kv_path", Type = FieldType.String, Description = "KV prefix path." },
        new FieldDefinition { Name = "timeout", Type = FieldType.Number, Description = "Timeout in milliseconds." },
        new FieldDefinition { Name = "token", Type = FieldType.String, Referenceable = true, Description = ConsulTokenDescription },
        new FieldDefinition { Name = "tls_verify", Type = FieldType.Boolean, Default = true, Description = "Turn on TLS verification." },
        new FieldDefinition { Name = "tls_server_name", Type = FieldType.String, Description = "SNI used in request, default to host if omitted." },
        new FieldDefinition { Name = "auth_method", Type = FieldType.String, Default = "token", OneOf = ["token", "kubernetes"], Description = "Auth Method, default to token, can be 'token' or 'kubernetes'." },
        new FieldDefinition { Name = "auth_path", Type = FieldType.String, Description = "Vault's authentication path to use." },
        new FieldDefinition { Name = "auth_role", Type = FieldType.String, Description = "The role to try and assign." },
        new FieldDefinition { Name = "jwt_path", Type = FieldType.String, Description = "The path to the JWT." },
    ];

    private static FieldDefinition Record(string name, IReadOnlyList<FieldDefinition> fields) =>
        new() { Name = name, Type = FieldType.Record, Fields = fields };

    private static CheckResult ValidateNamespace(System.Text.Json.Nodes.JsonNode value)
    {
        var text = value.GetValue<string>();
        if (text.Length == 0)
        {
            return CheckResult.Ok;
        }

        foreach (var word in AcmeReservedWords.All)
        {
            if (text.StartsWith(word, StringComparison.Ordinal))
            {
                return CheckResult.Fail("namespace can't be prefixed with reserved word: " + word);
            }
        }

        return CheckResult.Ok;
    }
}
