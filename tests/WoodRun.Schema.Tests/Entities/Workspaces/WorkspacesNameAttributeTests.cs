using WoodRun.Schema.Entities;
using WoodRun.Schema.Entities.Workspaces;

namespace WoodRun.Schema.Tests.Entities.Workspaces;

public sealed class WorkspacesNameAttributeTests
{
    private readonly EntitySchema _workspaces = EntityTestSchemas.Entity(new SchemaRegistry(), WorkspacesDefinition.Definition);

    [Fact(DisplayName = "rejects invalid names")]
    public void Rejects_invalid_names()
    {
        foreach (var name in TestNames.Invalid)
        {
            var result = Validate(name);
            ErrorAssert.Invalid(result);
            Assert.Contains("invalid", result.Errors!.GetMessage("name"), StringComparison.Ordinal);
        }
    }

    [Fact(DisplayName = "rejects reserved names")]
    public void Rejects_reserved_names()
    {
        foreach (var name in EntitySchemas.CoreEntityNames)
        {
            var result = Validate(name);
            ErrorAssert.Invalid(result);
            Assert.Contains(
                "must not be one of: workspaces, consumers, certificates, services, routes, snis, upstreams, targets, plugins, tags, ca_certificates, clustering_data_planes, parameters",
                result.Errors!.GetMessage("name"),
                StringComparison.Ordinal);
        }
    }

    [Fact(DisplayName = "accepts valid names")]
    public void Accepts_valid_names()
    {
        foreach (var name in TestNames.Valid)
        {
            ErrorAssert.Valid(Validate(name));
        }
    }

    private ValidationResult Validate(string name) =>
        _workspaces.Validate(new JsonObject { ["name"] = name, ["config"] = new JsonObject(), ["meta"] = new JsonObject() });
}
