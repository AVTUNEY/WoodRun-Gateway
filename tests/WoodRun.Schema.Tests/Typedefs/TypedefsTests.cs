using WoodRun.Schema.Typedefs;

namespace WoodRun.Schema.Tests.Typedefs;

public sealed class TypedefsTests
{
    private const string AValidUuid = "cbb297c0-a956-486d-ad1d-f9b42df9465a";
    private const string ABlankUuid = "00000000-0000-0000-0000-000000000000";

    [Fact(DisplayName = "features sni typedef")]
    public void Features_sni_typedef()
    {
        var test = Single(NetworkTypedefs.Sni);

        Assert.True(Valid(test, "example.com"));
        Assert.True(Valid(test, "9foo.te-st.bar.test"));
        Assert.False(Valid(test, "127.0.0.1"));
        Assert.False(Valid(test, "example.com:80"));
        Assert.False(Valid(test, "[::1]"));
    }

    [Fact(DisplayName = "features certificate typedef")]
    public void Features_certificate_typedef()
    {
        var test = Single(CryptoTypedefs.Certificate);

        Assert.True(Valid(test, TestKeys.RsaCertificate().Certificate));
        Assert.True(Valid(test, TestKeys.EcCertificate().Certificate));
        Assert.Contains("expected a string", Error(test, JsonValue.Create(42)));
        Assert.Contains("invalid certificate", Error(test, JsonValue.Create("not a certificate")));
        Assert.Contains("invalid certificate", Error(test, JsonValue.Create("-----BEGIN CERTIFICATE-----\n-----END CERTIFICATE-----\n")));
    }

    [Fact(DisplayName = "features key typedef")]
    public void Features_key_typedef()
    {
        var test = Single(CryptoTypedefs.Key);
        var (publicKey, privateKey) = TestKeys.RsaKeyPair();

        Assert.True(Valid(test, TestKeys.RsaCertificate().Key));
        Assert.True(Valid(test, privateKey));
        Assert.True(Valid(test, publicKey));
        Assert.Contains("expected a string", Error(test, JsonValue.Create(42)));
        Assert.Contains("invalid key", Error(test, JsonValue.Create("not a key")));
        Assert.Contains("invalid key", Error(test, JsonValue.Create("-----BEGIN PRIVATE KEY-----\n-----END PRIVATE KEY-----\n")));
    }

    [Fact(DisplayName = "features port typedef")]
    public void Features_port_typedef()
    {
        var test = Single(CommonTypedefs.Port);

        Assert.True(Valid(test, 1024));
        Assert.True(Valid(test, 65535));
        Assert.True(Valid(test, 65535.0));
        Assert.False(Valid(test, "get"));
        Assert.False(Valid(test, 65536));
        Assert.False(Valid(test, 65536.1));
    }

    [Fact(DisplayName = "features protocol typedef")]
    public void Features_protocol_typedef()
    {
        var test = Single(CommonTypedefs.Protocol);

        Assert.True(Valid(test, "http"));
        Assert.True(Valid(test, "https"));
        Assert.False(Valid(test, "ftp"));
        Assert.False(test.Validate(TestJson.Object("""{"f": {}}""")).IsValid);
    }

    [Fact(DisplayName = "features timeout typedef")]
    public void Features_timeout_typedef()
    {
        var test = Single(CommonTypedefs.Timeout);

        Assert.True(Valid(test, 120));
        Assert.True(Valid(test, 0));
        Assert.False(Valid(test, -1));
        Assert.False(Valid(test, double.PositiveInfinity));
    }

    [Fact(DisplayName = "features uuid typedef")]
    public void Features_uuid_typedef() => AssertUuid(Single(CommonTypedefs.Uuid));

    [Fact(DisplayName = "features semantic_version typedef")]
    public void Features_semantic_version_typedef()
    {
        var test = Single(CommonTypedefs.SemanticVersion);

        foreach (var version in new[] { "1", "1.2", "1.2.3", "100.200.300", "1.2.3-rc.1", "1.2.3-alpha.1", "1.2.3-beta.1", "1.2.3.4-enterprise-edition" })
        {
            Assert.True(Valid(test, version), version);
        }

        Assert.False(Valid(test, "hello"));
        Assert.False(Valid(test, ".1"));
        Assert.False(Valid(test, "1..1"));
    }

    [Fact(DisplayName = "features http_method typedef")]
    public void Features_http_method_typedef()
    {
        var test = Single(CommonTypedefs.HttpMethod);

        Assert.True(Valid(test, "GET"));
        Assert.True(Valid(test, "FOOBAR"));
        Assert.False(Valid(test, "get"));
        Assert.False(Valid(test, 123));
    }

    [Fact(DisplayName = "allows typedefs to be customized")]
    public void Allows_typedefs_to_be_customized()
    {
        var test = Single(CommonTypedefs.Timeout with { Default = 120 });

        var data = test.ProcessAutoFields([], ProcessContext.Insert).Data!;
        Assert.True(test.Validate(data).IsValid);
        TestJson.Equal("120", data["f"]);

        data = test.ProcessAutoFields(TestJson.Object("""{"f": 900}"""), ProcessContext.Insert).Data!;
        Assert.True(test.Validate(data).IsValid);
        TestJson.Equal("900", data["f"]);
    }

    [Fact(DisplayName = "supports function-call syntax")]
    public void Supports_function_call_syntax() => AssertUuid(Single(CommonTypedefs.Uuid with { }));

    [Fact(DisplayName = "allows overriding typedefs with boolean false")]
    public void Allows_overriding_typedefs_with_boolean_false()
    {
        Assert.True(CommonTypedefs.Uuid.Auto);
        Assert.False((CommonTypedefs.Uuid with { Auto = false }).Auto);
    }

    [Fact(DisplayName = "features pem")]
    public void Features_pem()
    {
        var test = Single(CryptoTypedefs.Pem);
        var (publicKey, privateKey) = TestKeys.EcKeyPair();
        var (anotherPublicKey, anotherPrivateKey) = TestKeys.EcKeyPair();

        Assert.True(ValidPem(test, publicKey, null));
        Assert.True(ValidPem(test, null, privateKey));
        Assert.False(ValidPem(test, null, publicKey));
        Assert.False(ValidPem(test, privateKey, null));
        Assert.True(ValidPem(test, publicKey, privateKey));
        Assert.False(ValidPem(test, anotherPublicKey, privateKey));
        Assert.False(ValidPem(test, publicKey, anotherPrivateKey));
    }

    private static void AssertUuid(EntitySchema test)
    {
        Assert.True(Valid(test, AValidUuid));
        Assert.True(Valid(test, ABlankUuid));
        Assert.False(Valid(test, "hello"));
        Assert.False(Valid(test, 123));
    }

    private static EntitySchema Single(FieldDefinition typedef) =>
        EntitySchema.Create(new SchemaDefinition { Fields = [typedef with { Name = "f" }] });

    private static bool Valid(EntitySchema schema, string value) => schema.Validate(new JsonObject { ["f"] = value }).IsValid;

    private static bool Valid(EntitySchema schema, double value) => schema.Validate(new JsonObject { ["f"] = value }).IsValid;

    private static string Error(EntitySchema schema, JsonNode value) =>
        schema.Validate(new JsonObject { ["f"] = value }).Errors?.GetMessage("f") ?? "";

    private static bool ValidPem(EntitySchema schema, string? publicKey, string? privateKey)
    {
        var pem = new JsonObject();
        if (publicKey is not null)
        {
            pem["public_key"] = publicKey;
        }

        if (privateKey is not null)
        {
            pem["private_key"] = privateKey;
        }

        return schema.Validate(new JsonObject { ["f"] = pem }).IsValid;
    }
}
