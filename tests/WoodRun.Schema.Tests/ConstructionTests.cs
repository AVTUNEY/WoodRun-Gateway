namespace WoodRun.Schema.Tests;

public sealed class ConstructionTests
{
    [Fact(DisplayName = "fails if no definition is given")]
    public void Fails_if_no_definition_is_given() =>
        Assert.Throws<ArgumentNullException>(static () => EntitySchema.TryCreate(null!));

    [Fact(DisplayName = "fails if schema fields are not defined")]
    public void Fails_if_schema_fields_are_not_defined()
    {
        var result = EntitySchema.TryCreate(new SchemaDefinition { Fields = null! });

        Assert.Null(result.Schema);
        Assert.Equal("error in schema definition: no 'fields' table", result.Error);
    }

    [Fact(DisplayName = "fails on invalid foreign reference")]
    public void Fails_on_invalid_foreign_reference()
    {
        var result = EntitySchema.TryCreate(new SchemaDefinition
        {
            Fields =
            [
                new FieldDefinition { Name = "f", Type = FieldType.Foreign, Reference = "invalid_reference" },
                new FieldDefinition { Name = "b", Type = FieldType.Number },
                new FieldDefinition { Name = "c", Type = FieldType.Number },
            ],
        });

        Assert.Null(result.Schema);
        Assert.Contains("invalid_reference", result.Error, StringComparison.Ordinal);
        Assert.Equal("schema refers to an invalid foreign entity: invalid_reference", result.Error);
    }
}
