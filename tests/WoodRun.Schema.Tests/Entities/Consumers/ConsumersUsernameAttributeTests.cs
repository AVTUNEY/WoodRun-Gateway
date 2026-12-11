using WoodRun.Schema.Entities.Consumers;

namespace WoodRun.Schema.Tests.Entities.Consumers;

public sealed class ConsumersUsernameAttributeTests
{
    [Fact(DisplayName = "accepts valid names")]
    public void Accepts_valid_names()
    {
        var consumers = EntityTestSchemas.Entity(new SchemaRegistry(), ConsumersDefinition.Definition);
        foreach (var name in TestNames.Valid)
        {
            ErrorAssert.Valid(consumers.Validate(new JsonObject { ["username"] = name }));
        }
    }
}
