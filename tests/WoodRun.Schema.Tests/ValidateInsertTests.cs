namespace WoodRun.Schema.Tests;

public sealed class ValidateInsertTests
{
    [Fact(DisplayName = "demands required fields")]
    public void Demands_required_fields()
    {
        var schema = EntitySchema.Create(new SchemaDefinition
        {
            Fields = [new FieldDefinition { Name = "f", Type = FieldType.Number, Required = true }],
        });

        ErrorAssert.Valid(schema.ValidateInsert(TestJson.Object("""{"f": 123}""")));
        ErrorAssert.Invalid(schema.ValidateInsert(TestJson.Object("{}")));
    }
}
