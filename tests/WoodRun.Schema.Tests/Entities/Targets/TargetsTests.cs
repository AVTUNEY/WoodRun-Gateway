using WoodRun.Schema.Entities.Certificates;
using WoodRun.Schema.Entities.Targets;
using WoodRun.Schema.Entities.Upstreams;

namespace WoodRun.Schema.Tests.Entities.Targets;

public sealed class TargetsTests
{
    [Fact(DisplayName = "validates")]
    public void Validates()
    {
        var targets = CreateTargets();
        var upstream = new JsonObject { ["id"] = Guid.NewGuid().ToString() };

        foreach (var target in new[] { "valid.name", "valid.name:8080", "12.34.56.78", "1.2.3.4:123" })
        {
            ErrorAssert.Valid(Validate(targets, target, upstream));
        }

        ErrorAssert.Equal(
            """{"target": "Invalid target ('\\\\bad\\\\////name////'); not a valid hostname or ip address"}""",
            Validate(targets, "\\\\bad\\\\////name////", upstream));
    }

    private static ValidationResult Validate(EntitySchema targets, string target, JsonObject upstream) =>
        targets.Validate(EntityTestSchemas.Insert(targets, new JsonObject { ["target"] = target, ["upstream"] = upstream.DeepClone() }));

    private static EntitySchema CreateTargets()
    {
        var registry = new SchemaRegistry();
        EntityTestSchemas.Plain(registry, CertificatesDefinition.Definition);
        EntityTestSchemas.Plain(registry, UpstreamsDefinition.Definition);
        return EntityTestSchemas.Plain(registry, TargetsDefinition.Definition);
    }
}
