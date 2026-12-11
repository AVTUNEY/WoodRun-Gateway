using WoodRun.Schema.Entities.Certificates;
using WoodRun.Schema.Entities.Services;

namespace WoodRun.Schema.Tests.Entities.Services;

internal static class ServicesFixture
{
    public const string AValidUuid = "cbb297c0-a956-486d-ad1d-f9b42df9465a";

    public static EntitySchema Create()
    {
        var registry = new SchemaRegistry();
        EntityTestSchemas.Plain(registry, CertificatesDefinition.Definition);
        return EntityTestSchemas.Plain(registry, ServicesDefinition.Definition);
    }

    public static ValidationResult Validate(string json) => Create().Validate(TestJson.Object(json));

    public static ValidationResult Validate(JsonObject service) => Create().Validate(service);

    public static JsonObject Service(string host, string path) => new()
    {
        ["protocol"] = "http",
        ["host"] = host,
        ["port"] = 80,
        ["path"] = path,
        ["enabled"] = true,
    };
}
