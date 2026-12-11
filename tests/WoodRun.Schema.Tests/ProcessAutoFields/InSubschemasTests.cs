namespace WoodRun.Schema.Tests.ProcessAutoFields;

public sealed class InSubschemasTests
{
    private const string SubschemaName = "my_subschema";
    private const string FullInputJson = """{"name": "my_subschema", "config": {"foo": "hello"}}""";

    [Fact(DisplayName = "a specialized field can set a default")]
    public void A_specialized_field_can_set_a_default()
    {
        var schema = CreateSchemaWithSubschema(new FieldDefinition { Name = "foo", Type = FieldType.String, Default = "bar" });

        var input = TestJson.Object(FullInputJson);
        ErrorAssert.Valid(schema.Validate(input));
        var output = schema.ProcessAutoFields(input, ProcessContext.Insert);
        TestJson.Equal(FullInputJson, output.Data);

        input = TestJson.Object("""{"name": "my_subschema"}""");
        ErrorAssert.Valid(schema.Validate(input));
        output = schema.ProcessAutoFields(input, ProcessContext.Insert);
        TestJson.Equal("""{"name": "my_subschema", "config": {"foo": "bla"}}""", output.Data);
    }

    [Fact(DisplayName = "removes fields that have been removed from the schema (on select context)")]
    public void Removes_fields_that_have_been_removed_from_the_schema_on_select_context()
    {
        var schema = CreateSchemaWithSubschema(new FieldDefinition { Name = "foo", Type = FieldType.String });
        var input = TestJson.Object("""{"name": "my_subschema", "config": {"foo": "hello", "bar": "world"}}""");

        var output = schema.ProcessAutoFields(input, ProcessContext.Select);

        TestJson.Equal("""{"name": "my_subschema", "config": {"foo": "hello"}}""", output.Data);
    }

    private static EntitySchema CreateSchemaWithSubschema(FieldDefinition fooField)
    {
        var schema = EntitySchema.Create(new SchemaDefinition
        {
            Name = "test",
            SubschemaKey = "name",
            Fields =
            [
                new FieldDefinition { Name = "name", Type = FieldType.String, Required = true },
                new FieldDefinition { Name = "config", Type = FieldType.Record, Abstract = true },
            ],
        });
        var error = schema.NewSubschema(SubschemaName, new SchemaDefinition
        {
            Fields =
            [
                new FieldDefinition
                {
                    Name = "config",
                    Type = FieldType.Record,
                    Fields = [fooField],
                    Default = Literal.Json("""{"foo": "bla"}"""),
                },
            ],
        });
        Assert.Null(error);
        return schema;
    }
}
