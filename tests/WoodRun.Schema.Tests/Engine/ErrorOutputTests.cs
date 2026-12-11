namespace WoodRun.Schema.Tests.Engine;

public sealed class ErrorOutputTests
{
    [Fact]
    public void Element_errors_serialize_as_a_json_array_with_nulls_for_valid_positions()
    {
        var schema = EntitySchema.Create(new SchemaDefinition
        {
            Fields = [new FieldDefinition { Name = "f", Type = FieldType.Array, Elements = new() { Type = FieldType.Number } }],
        });

        var result = schema.Validate(TestJson.Object("""{"f": [1, "x", 2, "y"]}"""));

        ErrorAssert.Equal("""{"f": [null, "expected a number", null, "expected a number"]}""", result);
    }

    [Fact]
    public void Entity_errors_serialize_under_the_entity_key()
    {
        var schema = EntitySchema.Create(new SchemaDefinition
        {
            Fields =
            [
                new FieldDefinition { Name = "a", Type = FieldType.String },
                new FieldDefinition { Name = "b", Type = FieldType.String },
            ],
            EntityChecks = [new AtLeastOneOfCheck(["a", "b"])],
        });

        var result = schema.Validate(TestJson.Object("{}"));

        ErrorAssert.Equal("""{"@entity": ["at least one of these fields must be non-empty: 'a', 'b'"]}""", result);
        Assert.Equal("Validation error: at least one of these fields must be non-empty: 'a', 'b'", result.Errors!.ToErrorString());
    }

    [Fact]
    public void Error_string_lists_entity_errors_first_then_fields()
    {
        var errors = new ErrorTree();
        errors.Set("a", "expected a string");
        errors.AddEntityError("first");
        errors.AddEntityError("second");

        Assert.Equal("Validation error: first; second; a: expected a string", errors.ToErrorString());
    }

    [Fact]
    public void Error_string_nests_record_errors()
    {
        var schema = EntitySchema.Create(new SchemaDefinition
        {
            Fields =
            [
                new FieldDefinition
                {
                    Name = "config",
                    Type = FieldType.Record,
                    Fields = [new FieldDefinition { Name = "foo", Type = FieldType.String }],
                },
            ],
        });

        var result = schema.Validate(TestJson.Object("""{"config": {"foo": 1}}"""));

        ErrorAssert.Equal("""{"config": {"foo": "expected a string"}}""", result);
        Assert.Equal("Validation error: config: Validation error: foo: expected a string", result.Errors!.ToErrorString());
    }

    [Fact]
    public void Error_string_only_lists_element_errors_up_to_the_first_gap()
    {
        var elements = new ErrorTree();
        elements.Set(2, "expected a number");
        var errors = new ErrorTree();
        errors.Set("f", elements);

        Assert.Equal("Validation error: f: Validation error: ", errors.ToErrorString());
    }

    [Fact]
    public void Empty_error_tree_serializes_as_an_empty_object_and_has_no_string()
    {
        var errors = new ErrorTree();

        TestJson.Equal("{}", errors.ToJson());
        Assert.Null(errors.ToErrorString());
    }
}
