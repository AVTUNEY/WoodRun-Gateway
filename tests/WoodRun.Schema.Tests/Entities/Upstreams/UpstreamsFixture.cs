using WoodRun.Schema.Entities.Certificates;
using WoodRun.Schema.Entities.Upstreams;

namespace WoodRun.Schema.Tests.Entities.Upstreams;

internal static class UpstreamsFixture
{
    public static EntitySchema Create()
    {
        var registry = new SchemaRegistry();
        EntityTestSchemas.Plain(registry, CertificatesDefinition.Definition);
        return EntityTestSchemas.Plain(registry, UpstreamsDefinition.Definition);
    }

    public static ValidationResult InsertAndValidate(string json) => EntityTestSchemas.InsertAndValidate(Create(), json);

    public static ValidationResult Validate(string json) => Create().Validate(TestJson.Object(json));
}
