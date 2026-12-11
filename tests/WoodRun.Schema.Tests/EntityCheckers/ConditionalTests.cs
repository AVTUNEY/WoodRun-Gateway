namespace WoodRun.Schema.Tests.EntityCheckers;

public sealed class ConditionalTests
{
    [Fact(DisplayName = "can check on false")]
    public void Can_check_on_false()
    {
        var schema = EntitySchema.Create(new SchemaDefinition
        {
            Fields =
            [
                new FieldDefinition { Name = "a", Type = FieldType.Boolean },
                new FieldDefinition { Name = "b", Type = FieldType.Boolean },
            ],
            EntityChecks =
            [
                new ConditionalCheck
                {
                    IfField = "a",
                    IfMatch = new FieldDefinition { Eq = true },
                    ThenField = "b",
                    ThenMatch = new FieldDefinition { Eq = false },
                    ThenErr = "can't have a and b at the same time",
                },
            ],
        });

        ErrorAssert.Valid(schema.ValidateInsert(TestJson.Object("""{"a": true, "b": false}""")));

        var result = schema.ValidateInsert(TestJson.Object("""{"a": true, "b": true}"""));
        ErrorAssert.Invalid(result);
        Assert.Equal(["can't have a and b at the same time"], result.Errors!.EntityErrors);
    }

    [Fact(DisplayName = "supports a custom error message")]
    public void Supports_a_custom_error_message()
    {
        var schema = EntitySchema.Create(new SchemaDefinition
        {
            Fields =
            [
                new FieldDefinition { Name = "a", Type = FieldType.Number },
                new FieldDefinition { Name = "b", Type = FieldType.String },
                new FieldDefinition { Name = "c", Type = FieldType.String },
            ],
            EntityChecks =
            [
                new ConditionalCheck
                {
                    IfField = "a",
                    IfMatch = new FieldDefinition { Gt = 0 },
                    ThenField = "b",
                    ThenMatch = new FieldDefinition { Gt = 0 },
                    ThenErr = "must set 'b > 0' if '%s' is like this",
                },
            ],
        });

        var result = schema.ValidateInsert(TestJson.Object("""{"a": 1, "b": 0}"""));

        ErrorAssert.Invalid(result);
        Assert.Equal(["must set 'b > 0' if 'a' is like this"], result.Errors!.EntityErrors);
    }
}
