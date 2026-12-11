using System.Text.RegularExpressions;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.EntityChecks;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Traffic.Acme;

internal static partial class AcmeSchema
{
    public const string Name = "acme";
    public const string ShmStorage = "shm";
    public const string WoodRunStorage = "woodrun";
    public const string RedisStorage = "redis";
    public const string ConsulStorage = "consul";
    public const string VaultStorage = "vault";
    public const string RsaCertType = "rsa";

    private const string StorageDescription = "The backend storage type to use. In DB-less mode and Konnect, `woodrun` storage is unavailable. In hybrid mode and Konnect, `shm` storage is unavailable. `shm` storage does not persist during WoodRun restarts and does not work for WoodRun running on different machines, so consider using one of `woodrun`, `redis`, `consul`, or `vault` in production.";
    private const string TosError = "terms of service must be accepted, see https://letsencrypt.org/repository/";

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        Fields =
        [
            CommonTypedefs.NoConsumer with { Name = "consumer" },
            CommonTypedefs.NoService with { Name = "service" },
            CommonTypedefs.NoRoute with { Name = "route" },
            CommonTypedefs.ProtocolsHttp with { Name = "protocols" },
            new FieldDefinition { Name = "config", Type = FieldType.Record, Fields = ConfigFields() },
        ],
        EntityChecks =
        [
            new ConditionalCheck
            {
                IfField = "config.api_uri",
                IfMatch = new FieldDefinition { OneOf = ["https://acme-v02.api.letsencrypt.org", "https://acme-staging-v02.api.letsencrypt.org"] },
                ThenField = "config.tos_accepted",
                ThenMatch = new FieldDefinition { Eq = true },
                ThenErr = TosError,
            },
            RedisRequired("config.storage_config.redis.host"),
            RedisRequired("config.storage_config.redis.port"),
        ],
    };

    private static IReadOnlyList<FieldDefinition> ConfigFields() =>
    [
        new FieldDefinition { Name = "account_email", Type = FieldType.String, Match = new LuaPattern("%w*%p*@+%w*%.?%w*", EmailPattern()), Required = true, Encrypted = true, Referenceable = true, Description = "The account identifier. Can be reused in a different plugin instance." },
        new FieldDefinition { Name = "account_key", Type = FieldType.Record, Required = false, Fields = AcmeStorageSchemas.AccountKey, Description = "The private key associated with the account." },
        NetworkTypedefs.Url with { Name = "api_uri", Default = AcmeConfig.DefaultApiUri },
        new FieldDefinition { Name = "tos_accepted", Type = FieldType.Boolean, Default = false, Description = "If you are using Let's Encrypt, you must set this to `true` to agree the terms of service." },
        new FieldDefinition { Name = "eab_kid", Type = FieldType.String, Encrypted = true, Referenceable = true, Description = "External account binding (EAB) key id. You usually don't need to set this unless it is explicitly required by the CA." },
        new FieldDefinition { Name = "eab_hmac_key", Type = FieldType.String, Encrypted = true, Referenceable = true, Description = "External account binding (EAB) base64-encoded URL string of the HMAC key. You usually don't need to set this unless it is explicitly required by the CA." },
        new FieldDefinition { Name = "cert_type", Type = FieldType.String, Default = RsaCertType, OneOf = [RsaCertType, "ecc"], Description = "The certificate type to create. The possible values are `rsa` for RSA certificate or `ecc` for EC certificate." },
        new FieldDefinition { Name = "rsa_key_size", Type = FieldType.Number, Default = 4096, OneOf = [2048, 3072, 4096], Description = "RSA private key size for the certificate. The possible values are 2048, 3072, or 4096." },
        new FieldDefinition { Name = "renew_threshold_days", Type = FieldType.Number, Default = 14, Description = "Days remaining to renew the certificate before it expires." },
        RouterTypedefs.Hosts with { Name = "domains" },
        new FieldDefinition { Name = "allow_any_domain", Type = FieldType.Boolean, Default = false, Description = "If set to `true`, the plugin allows all domains and ignores any values in the `domains` list." },
        new FieldDefinition { Name = "fail_backoff_minutes", Type = FieldType.Number, Default = 5, Description = "Minutes to wait for each domain that fails to create a certificate. This applies to both a\nnew certificate and a renewal certificate." },
        new FieldDefinition { Name = "storage", Type = FieldType.String, Default = ShmStorage, OneOf = [WoodRunStorage, ShmStorage, RedisStorage, ConsulStorage, VaultStorage], Description = StorageDescription },
        new FieldDefinition { Name = "storage_config", Type = FieldType.Record, Fields = AcmeStorageSchemas.StorageConfig },
        new FieldDefinition { Name = "preferred_chain", Type = FieldType.String, Description = "A string value that specifies the preferred certificate chain to use when generating certificates." },
        new FieldDefinition { Name = "enable_ipv4_common_name", Type = FieldType.Boolean, Default = true, Description = "A boolean value that controls whether to include the IPv4 address in the common name field of generated certificates." },
    ];

    private static ConditionalCheck RedisRequired(string field) => new()
    {
        IfField = "config.storage",
        IfMatch = new FieldDefinition { Eq = RedisStorage },
        ThenField = field,
        ThenMatch = new FieldDefinition { Required = true },
    };

    [GeneratedRegex("[0-9A-Za-z]*[!-/:-@\\[-`{-~]*@+[0-9A-Za-z]*\\.?[0-9A-Za-z]*", RegexOptions.CultureInvariant)]
    private static partial Regex EmailPattern();
}
