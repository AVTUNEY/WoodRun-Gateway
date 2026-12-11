using System.Security.Cryptography;
using WoodRun.Schema.Entities;
using WoodRun.Schema.Tests.Typedefs;

namespace WoodRun.Schema.Tests.Entities;

public sealed class CryptoEntityChecksTests
{
    private readonly SchemaRegistry _registry = EntitySchemas.Build();

    [Fact(DisplayName = "certificates: accepts a matching key and rejects another one")]
    public void Certificates_check_the_key()
    {
        var (certificate, key) = TestKeys.RsaCertificate();
        var (_, otherKey) = TestKeys.RsaCertificate();

        ErrorAssert.Valid(Validate("certificates", new JsonObject { ["cert"] = certificate, ["key"] = key }));
        ErrorAssert.Equal(
            """{"@entity": ["certificate does not match key"]}""",
            Validate("certificates", new JsonObject { ["cert"] = certificate, ["key"] = otherKey }));
    }

    [Fact(DisplayName = "certificates: the alternative certificate needs another key type")]
    public void Certificates_need_different_key_types()
    {
        var (certificate, key) = TestKeys.RsaCertificate();
        var (alternative, alternativeKey) = TestKeys.RsaCertificate();
        var (ecCertificate, ecKey) = TestKeys.EcCertificate();

        ErrorAssert.Equal(
            """{"@entity": ["certificate and alternative certificate need to have different type (e.g. RSA and ECDSA), the provided certificates were both of the same type"]}""",
            Validate("certificates", Certificate(certificate, key, alternative, alternativeKey)));
        ErrorAssert.Valid(Validate("certificates", Certificate(certificate, key, ecCertificate, ecKey)));
    }

    [Fact(DisplayName = "ca_certificates: requires the CA basic constraint and computes the digest")]
    public void Ca_certificates_check_the_authority()
    {
        var (authority, _) = TestKeys.RsaCertificate(isAuthority: true);
        var (leaf, _) = TestKeys.RsaCertificate();
        var (expired, _) = TestKeys.RsaCertificate(isAuthority: true, validDays: -1);

        ErrorAssert.Valid(Validate("ca_certificates", new JsonObject { ["cert"] = authority }));
        Assert.Equal(
            ["certificate does not appear to be a CA because it is missing the \"CA\" basic constraint"],
            Validate("ca_certificates", new JsonObject { ["cert"] = leaf }).Errors!.EntityErrors);
        Assert.Equal(
            ["certificate expired, \"Not After\" time is in the past"],
            Validate("ca_certificates", new JsonObject { ["cert"] = expired }).Errors!.EntityErrors);
        Assert.Equal(["please submit only one certificate at a time"], Validate("ca_certificates", new JsonObject { ["cert"] = authority + "\n" + authority }).Errors!.EntityErrors);

        var schema = _registry.Get("ca_certificates")!;
        var transformed = schema.Transform(new JsonObject { ["cert"] = authority });
        Assert.Equal(64, ((string)transformed.Data!["cert_digest"]!).Length);
    }

    [Fact(DisplayName = "keys: validates JWK and PEM material")]
    public void Keys_validate_key_material()
    {
        using var rsa = RSA.Create(2048);
        var parameters = rsa.ExportParameters(includePrivateParameters: false);
        var jwk = new JsonObject
        {
            ["kty"] = "RSA",
            ["kid"] = "one",
            ["n"] = Convert.ToBase64String(parameters.Modulus!).TrimEnd('=').Replace('+', '-').Replace('/', '_'),
            ["e"] = Convert.ToBase64String(parameters.Exponent!).TrimEnd('=').Replace('+', '-').Replace('/', '_'),
        }.ToJsonString();

        ErrorAssert.Valid(Validate("keys", new JsonObject { ["kid"] = "one", ["jwk"] = jwk }));
        Assert.Equal(["kid in jwk.kid must be equal to keys.kid"], Validate("keys", new JsonObject { ["kid"] = "two", ["jwk"] = jwk }).Errors!.EntityErrors);
        Assert.Equal(["could not json decode jwk string"], Validate("keys", new JsonObject { ["kid"] = "one", ["jwk"] = "{" }).Errors!.EntityErrors);
        Assert.Equal(
            ["could not load JWK, likely not a valid key"],
            Validate("keys", new JsonObject { ["kid"] = "one", ["jwk"] = """{"kid": "one", "kty": "oct"}""" }).Errors!.EntityErrors);

        var (publicKey, privateKey) = TestKeys.EcKeyPair();
        ErrorAssert.Valid(Validate("keys", new JsonObject { ["kid"] = "pem", ["pem"] = new JsonObject { ["public_key"] = publicKey, ["private_key"] = privateKey } }));
        ErrorAssert.Equal(
            """{"pem": "public key does not match private key"}""",
            Validate("keys", new JsonObject { ["kid"] = "pem", ["pem"] = new JsonObject { ["public_key"] = TestKeys.EcKeyPair().PublicKey, ["private_key"] = privateKey } }));
    }

    private static JsonObject Certificate(string cert, string key, string alternative, string alternativeKey) =>
        new() { ["cert"] = cert, ["key"] = key, ["cert_alt"] = alternative, ["key_alt"] = alternativeKey };

    private ValidationResult Validate(string entity, JsonObject input)
    {
        var schema = _registry.Get(entity)!;
        return schema.Validate(EntityTestSchemas.Insert(schema, input));
    }
}
