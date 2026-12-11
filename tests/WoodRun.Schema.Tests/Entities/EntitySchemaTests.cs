using WoodRun.Schema.Entities;

namespace WoodRun.Schema.Tests.Entities;

public sealed class EntitySchemaTests
{
    [Fact(DisplayName = "rejects fields with 'function' type")]
    public void Rejects_fields_with_function_type()
    {
        var result = Create(new FieldDefinition { Name = "f", Type = FieldType.Unknown, UnknownTypeName = "function" });

        Assert.Null(result.Schema);
        Assert.Equal("f: Entities cannot have function types.", result.Error);
    }

    [Fact(DisplayName = "rejects fields with 'nilable' types")]
    public void Rejects_fields_with_nilable_types()
    {
        var result = Create(new FieldDefinition { Name = "nilable", Type = FieldType.String, Nilable = true });

        Assert.Null(result.Schema);
        Assert.Equal("nilable: Entities cannot have nilable types.", result.Error);
    }

    [Fact(DisplayName = "rejects fields with non-string 'map' keys")]
    public void Rejects_fields_with_non_string_map_keys()
    {
        var result = Create(new FieldDefinition
        {
            Name = "a_map",
            Type = FieldType.Map,
            Keys = new FieldDefinition { Type = FieldType.Number },
            Values = new FieldDefinition { Type = FieldType.String },
        });

        Assert.Null(result.Schema);
        Assert.Equal("a_map: Entities map keys must be strings.", result.Error);
    }

    private static SchemaBuildResult Create(FieldDefinition field) =>
        EntityFactory.Create(new SchemaDefinition { Name = "invalid", Fields = [field] }, new SchemaRegistry());
}
