using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using WoodRun.Core.Entities;
using WoodRun.Schema;
using WoodRun.Schema.Entities;

namespace WoodRun.Core.Tests.Entities;

public sealed class EntityRoundTripTests
{
    private const string ServiceId = "a4fbd24e-6a52-4937-bd78-2536713072d2";

    private static readonly SchemaRegistry _expressions = EntitySchemas.Build(new EntitySchemaOptions { RouterFlavor = RouterFlavor.Expressions });

    private readonly SchemaRegistry _registry = EntitySchemas.Build();

    [Fact(DisplayName = "services round-trip through the record")]
    public void Services_round_trip() =>
        AssertRoundTrip<Service>("services", """{"url": "https://example.com:8443/api", "tags": ["a"], "ca_certificates": [], "tls_verify": true}""");

    [Fact(DisplayName = "routes round-trip through the record")]
    public void Routes_round_trip() => AssertRoundTrip<Route>("routes", $$"""
        {
          "protocols": ["http", "https"], "paths": ["/"], "hosts": ["example.com"], "methods": ["GET"],
          "headers": {"x-a": ["1", "2"]}, "service": {"id": "{{ServiceId}}"}, "path_handling": "v1"
        }
        """);

    [Fact(DisplayName = "stream routes round-trip through the record")]
    public void Stream_routes_round_trip() =>
        AssertRoundTrip<Route>("routes", """{"protocols": ["tls"], "snis": ["*.example.com"], "sources": [{"ip": "10.0.0.0/8"}], "destinations": [{"port": 443}]}""");

    [Fact(DisplayName = "expression routes round-trip through the record")]
    public void Expression_routes_round_trip()
    {
        var route = Validated(_expressions, "routes", """{"protocols": ["http"], "expression": "http.path == \"/\"", "priority": 70368744177663}""");
        AssertSame(route, EntityJson.ToJson(EntityJson.ToEntity<Route>(route)));
    }

    [Fact(DisplayName = "upstreams round-trip through the record")]
    public void Upstreams_round_trip() => AssertRoundTrip<Upstream>("upstreams", """
        {"name": "backend", "hash_on": "header", "hash_on_header": "x-id", "healthchecks": {"threshold": 50.5, "active": {"headers": {"x": ["y"]}}}}
        """);

    [Fact(DisplayName = "targets round-trip through the record")]
    public void Targets_round_trip() => AssertRoundTrip<Target>("targets", $$"""{"target": "10.0.0.1:80", "upstream": {"id": "{{ServiceId}}"} }""");

    [Fact(DisplayName = "consumers, key sets and parameters round-trip through the record")]
    public void Small_entities_round_trip()
    {
        AssertRoundTrip<Consumer>("consumers", """{"username": "alice", "custom_id": "1"}""");
        AssertRoundTrip<KeySet>("key_sets", """{"name": "set"}""");
        AssertRoundTrip<Parameter>("parameters", """{"key": "cluster_id", "value": "x"}""");
        AssertRoundTrip<Tag>("tags", $$"""{"tag": "a", "entity_name": "services", "entity_id": "{{ServiceId}}"}""");
    }

    [Fact(DisplayName = "workspaces, vaults and plugins keep their open records")]
    public void Open_records_round_trip()
    {
        AssertRoundTrip<Workspace>("workspaces", """{"name": "default"}""");
        AssertRoundTrip<Vault>("vaults", """{"prefix": "my-env", "name": "env", "config": {"prefix": "APP_"}}""");
        var plugin = TestJson("""{"id": "11111111-2222-3333-4444-555555555555", "name": "key-auth", "protocols": ["grpc"], "enabled": true, "config": {"key_names": ["apikey"]}, "route": null, "service": null, "consumer": null, "instance_name": null, "created_at": 1, "updated_at": 1, "tags": null}""");
        AssertSame(plugin, EntityJson.ToJson(EntityJson.ToEntity<PluginInstance>(plugin)));
    }

    [Fact(DisplayName = "certificates, SNIs, CA certificates and keys round-trip through the record")]
    public void Tls_entities_round_trip()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest("CN=ca", key, HashAlgorithmName.SHA256);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(30));
        var cert = JsonValue.Create(certificate.ExportCertificatePem()).ToJsonString();
        var pem = JsonValue.Create(key.ExportPkcs8PrivateKeyPem()).ToJsonString();

        AssertRoundTrip<Certificate>("certificates", $$"""{"cert": {{cert}}, "key": {{pem}}, "snis": ["a.example.com"]}""");
        AssertRoundTrip<Sni>("snis", $$"""{"name": "a.example.com", "certificate": {"id": "{{ServiceId}}"} }""");
        AssertRoundTrip<CaCertificate>("ca_certificates", $$"""{"cert": {{cert}}, "cert_digest": "abc"}""");
        AssertRoundTrip<Key>("keys", $$"""{"kid": "1", "pem": {"private_key": {{pem}}}, "set": {"id": "{{ServiceId}}"} }""");
    }

    [Fact(DisplayName = "integral numbers written as decimals still read into integer properties")]
    public void Integral_decimals_read_into_integers()
    {
        var service = Validated(_registry, "services", """{"host": "example.com", "port": 8080.0, "retries": 3.0}""");
        var record = EntityJson.ToEntity<Service>(service);

        Assert.Equal(8080, record.Port);
        Assert.Equal(3, record.Retries);
        Assert.Equal(Protocol.Http, record.Protocol);
    }

    private void AssertRoundTrip<T>(string entity, string json)
        where T : class
    {
        var validated = Validated(_registry, entity, json);
        AssertSame(validated, EntityJson.ToJson(EntityJson.ToEntity<T>(validated)));
    }

    private static JsonObject Validated(SchemaRegistry registry, string entity, string json)
    {
        var schema = registry.Get(entity)!;
        var processed = schema.ProcessAutoFields(TestJson(json), ProcessContext.Insert);
        Assert.True(processed.IsValid, processed.Errors?.ToString());
        var result = schema.Validate(processed.Data!);
        Assert.True(result.IsValid, result.Errors?.ToString());
        return processed.Data!;
    }

    private static void AssertSame(JsonObject expected, JsonObject actual)
    {
        var expectedText = JsonNode.Parse(expected.ToJsonString())!;
        var actualText = JsonNode.Parse(actual.ToJsonString())!;
        Assert.True(JsonNode.DeepEquals(expectedText, actualText), $"expected {expected.ToJsonString()}\nactual   {actual.ToJsonString()}");
    }

    private static JsonObject TestJson(string json) => JsonNode.Parse(json)!.AsObject();
}
