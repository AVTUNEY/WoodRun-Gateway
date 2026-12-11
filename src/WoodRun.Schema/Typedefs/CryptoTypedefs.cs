using WoodRun.Schema.Definitions;
using WoodRun.Schema.EntityChecks;
using WoodRun.Schema.Typedefs.Crypto;

namespace WoodRun.Schema.Typedefs;

public static class CryptoTypedefs
{
    private static readonly string[] _jwkOptionalStrings =
        ["x5t", "x5t#S256", "k", "x", "y", "crv", "n", "e", "d", "p", "q", "dp", "dq", "qi", "oth", "r", "t"];

    public static FieldDefinition Certificate { get; } = new()
    {
        Type = FieldType.String,
        CustomValidator = TextCheck.From(CryptoValidators.FindCertificateError),
        Description = "A string representing a certificate.",
    };

    public static FieldDefinition Key { get; } = new()
    {
        Type = FieldType.String,
        CustomValidator = TextCheck.From(CryptoValidators.FindKeyError),
        Description = "A string representing a key.",
    };

    public static FieldDefinition Pem { get; } = new()
    {
        Type = FieldType.Record,
        Required = false,
        Fields =
        [
            new FieldDefinition { Name = "private_key", Type = FieldType.String, Required = false, Referenceable = true, Encrypted = true },
            new FieldDefinition { Name = "public_key", Type = FieldType.String, Referenceable = true, Required = false },
        ],
        EntityChecks = [new AtLeastOneOfCheck(["private_key", "public_key"])],
        CustomValidator = CryptoValidators.CheckPemKeys,
        Description = "A pair of PEM-encoded public and private keys, which can be either a string or a reference to a credential in WoodRun Vault. If provided as strings, they must be valid PEM-encoded keys.",
    };

    public static IReadOnlyList<FieldDefinition> JwkFields { get; } =
    [
        OptionalString("issuer"),
        OptionalString("kty"),
        OptionalString("use"),
        OptionalStringArray("key_ops"),
        OptionalString("alg"),
        new FieldDefinition { Name = "kid", Type = FieldType.String, Required = true },
        OptionalString("x5u"),
        OptionalStringArray("x5c"),
        .. _jwkOptionalStrings.Select(OptionalString),
    ];

    public static FieldDefinition Jwk { get; } = new()
    {
        Type = FieldType.Record,
        Required = false,
        Fields = JwkFields,
        CustomValidator = TextCheck.From(CryptoValidators.FindJwkError),
        Description = "Custom type for representing a JSON Web Key (JWK).",
    };

    private static FieldDefinition OptionalString(string name) => new() { Name = name, Type = FieldType.String, Required = false };

    private static FieldDefinition OptionalStringArray(string name) => new()
    {
        Name = name,
        Type = FieldType.Array,
        Required = false,
        Elements = new FieldDefinition { Type = FieldType.String, Required = false },
    };
}
