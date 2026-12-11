namespace WoodRun.Schema.Tests;

public sealed class GetConstraintsTests
{
    [Fact(DisplayName = "returns empty constraints")]
    public void Returns_empty_constraints()
    {
        var registry = new SchemaRegistry();
        var entities = EntitySchema.Create(NamedSchema("test"), registry);

        Assert.Empty(entities.GetConstraints());
    }

    [Fact(DisplayName = "returns constraints")]
    public void Returns_constraints()
    {
        var registry = new SchemaRegistry();
        var entities1 = EntitySchema.Create(NamedSchema("test1"), registry);
        Assert.NotNull(entities1);
        var entities2 = EntitySchema.Create(ForeignSchema("test2", "foreign_reference1", null), registry);
        Assert.NotNull(entities2);
        var entities3 = EntitySchema.Create(ForeignSchema("test3", "foreign_reference2", "cascade"), registry);
        Assert.NotNull(entities3);

        var constraints = entities1.GetConstraints().OrderBy(static c => c.FieldName, StringComparer.Ordinal).ToList();

        Assert.Collection(
            constraints,
            first =>
            {
                Assert.Same(entities2, first.Schema);
                Assert.Equal("foreign_reference1", first.FieldName);
                Assert.Null(first.OnDelete);
            },
            second =>
            {
                Assert.Same(entities3, second.Schema);
                Assert.Equal("foreign_reference2", second.FieldName);
                Assert.Equal("cascade", second.OnDelete);
            });
    }

    [Fact(DisplayName = "merges workspaceable constraints")]
    public void Merges_workspaceable_constraints()
    {
        var registry = new SchemaRegistry();
        var workspaceEntity = EntitySchema.Create(NamedSchema("workspaces"), registry);
        Assert.NotNull(workspaceEntity);
        var entities2 = EntitySchema.Create(NamedSchema("test4") with { Workspaceable = true }, registry);
        Assert.NotNull(entities2);

        var constraints = workspaceEntity.GetConstraints();

        var constraint = Assert.Single(constraints);
        Assert.Same(entities2, constraint.Schema);
        Assert.Null(constraint.FieldName);
        Assert.Null(constraint.OnDelete);
    }

    private static SchemaDefinition NamedSchema(string name) => new()
    {
        Name = name,
        Fields = [new FieldDefinition { Name = "name", Type = FieldType.String }],
    };

    private static SchemaDefinition ForeignSchema(string name, string fieldName, string? onDelete) => new()
    {
        Name = name,
        Fields = [new FieldDefinition { Name = fieldName, Type = FieldType.Foreign, Reference = "test1", OnDelete = onDelete }],
    };
}
