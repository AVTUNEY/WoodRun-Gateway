using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using WoodRun.Declarative.Loading;

namespace WoodRun.Declarative.Tests.Loading;

public sealed class DeclarativeTests
{
    private readonly DeclarativeConfigLoader _loader = DeclarativeTestKit.CreateLoader();

    [Fact(DisplayName = "converts lyaml.null to ngx.null")]
    public void Converts_lyaml_null_to_ngx_null()
    {
        var result = _loader.ParseString("""
            _format_version: "1.1"
            routes:
              - name: null
                paths:
                - /
            """);

        Assert.True(result.IsValid, result.ErrorText);
        var route = result.Configuration!.EntitiesOf("routes").Values.First();
        Assert.True(route.ContainsKey("name"));
        Assert.Null(route["name"]);
        DeclarativeTestKit.SameJson("""["/"]""", route["paths"]);
    }

    [Fact(DisplayName = "ttl fields are accepted in DB-less schema validation")]
    public void Ttl_fields_are_accepted_in_db_less_schema_validation()
    {
        var result = DeclarativeTestKit.CreateBundledLoader().ParseString("""
            _format_version: '2.1'
            consumers:
            - custom_id: ~
              id: e150d090-4d53-4e55-bff8-efaaccd34ec4
              tags: ~
              username: bar@example.com
            services:
            keyauth_credentials:
            - created_at: 1593624542
              id: 3f9066ef-b91b-4d1d-a05a-28619401c1ad
              tags: ~
              ttl: ~
              key: test
              consumer: e150d090-4d53-4e55-bff8-efaaccd34ec4
            """);

        Assert.True(result.IsValid, result.ErrorText);
        Assert.Null(result.Configuration!.EntitiesOf("keyauth_credentials")["3f9066ef-b91b-4d1d-a05a-28619401c1ad"]["ttl"]);
    }

    [Fact(DisplayName = "utilizes the schema name, workspace id, field name, and checksum of the field value", Skip = SkipReasons.LmdbKeys)]
    public void Unique_field_key_utilizes_the_schema_name_workspace_id_field_name_and_checksum()
    {
    }

    [Fact(DisplayName = "does not omits the workspace id when 'unique_across_ws' is 'true'", Skip = SkipReasons.LmdbKeys)]
    public void Unique_field_key_does_not_omit_the_workspace_id()
    {
    }

    [Fact(DisplayName = "parse nested entities correctly")]
    public void Parse_nested_entities_correctly()
    {
        var (certificate, key) = SelfSignedCertificate();
        var certificateId = Guid.NewGuid().ToString();
        var config = new JsonObject
        {
            ["_format_version"] = "3.0",
            ["certificates"] = new JsonArray(new JsonObject
            {
                ["cert"] = certificate,
                ["id"] = certificateId,
                ["key"] = key,
                ["snis"] = new JsonArray(new JsonObject { ["id"] = Guid.NewGuid().ToString(), ["name"] = "alpha.example" }),
            }),
            ["consumers"] = new JsonArray(new JsonObject
            {
                ["basicauth_credentials"] = new JsonArray(new JsonObject { ["password"] = "qwerty", ["username"] = "qwerty" }),
                ["username"] = "consumerA",
            }),
        };

        var result = DeclarativeTestKit.CreateBundledLoader().ParseTable(config);

        Assert.True(result.IsValid, result.ErrorText);
        Assert.NotEmpty(result.Configuration!.EntitiesOf("snis"));
        Assert.Equal("alpha.example", result.Configuration.EntitiesOf("certificates")[certificateId]["snis"]![0]!["name"]!.GetValue<string>());
        Assert.Single(result.Configuration.EntitiesOf("basicauth_credentials"));
    }

    [Fact(DisplayName = "parse nested entities correctly (core entities)")]
    public void Parse_nested_core_entities_correctly()
    {
        var (certificate, key) = SelfSignedCertificate();
        var certificateId = Guid.NewGuid().ToString();
        var sniId = Guid.NewGuid().ToString();
        var config = new JsonObject
        {
            ["_format_version"] = "3.0",
            ["certificates"] = new JsonArray(new JsonObject
            {
                ["cert"] = certificate,
                ["id"] = certificateId,
                ["key"] = key,
                ["snis"] = new JsonArray(new JsonObject { ["id"] = sniId, ["name"] = "alpha.example" }),
            }),
            ["consumers"] = new JsonArray(new JsonObject { ["username"] = "consumerA" }),
        };

        var result = _loader.ParseTable(config);

        Assert.True(result.IsValid, result.ErrorText);
        var entities = result.Configuration!;
        Assert.NotEmpty(entities.EntitiesOf("snis"));
        Assert.Equal("alpha.example", entities.EntitiesOf("certificates")[certificateId]["snis"]![0]!["name"]!.GetValue<string>());
        DeclarativeTestKit.SameJson($$"""{"id":"{{certificateId}}"}""", entities.EntitiesOf("snis")[sniId]["certificate"]);
    }

    private static (string Certificate, string Key) SelfSignedCertificate()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest("CN=alpha.example", key, HashAlgorithmName.SHA256);
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(30));
        return (certificate.ExportCertificatePem(), key.ExportPkcs8PrivateKeyPem());
    }
}
