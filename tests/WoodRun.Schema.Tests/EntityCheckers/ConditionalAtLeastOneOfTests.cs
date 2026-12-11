namespace WoodRun.Schema.Tests.EntityCheckers;

public sealed class ConditionalAtLeastOneOfTests
{
    [Fact(DisplayName = "sanity")]
    public void Sanity()
    {
        var schema = CreateSchema();

        var failing = schema.ValidateInsert(TestJson.Object("""{"a": 1}"""));
        ErrorAssert.Invalid(failing);
        Assert.Equal(["at least one of these fields must be non-empty: 'b', 'c'"], failing.Errors!.EntityErrors);

        var passing = schema.ValidateInsert(TestJson.Object("""{"a": 1, "b": "foo"}"""));
        Assert.Null(passing.Errors);
        ErrorAssert.Valid(passing);
    }

    [Fact(DisplayName = "does not run when condition is evaluated to false")]
    public void Does_not_run_when_condition_is_evaluated_to_false()
    {
        var result = CreateSchema().ValidateInsert(TestJson.Object("""{"a": 0}"""));

        Assert.Null(result.Errors);
        ErrorAssert.Valid(result);
    }

    [Fact(DisplayName = "does not run when the 'if_field' is missing")]
    public void Does_not_run_when_the_if_field_is_missing()
    {
        var result = CreateSchema().ValidateInsert(TestJson.Object("""{"b": "foo"}"""));

        Assert.Null(result.Errors);
        ErrorAssert.Valid(result);
    }

    [Fact(DisplayName = "works on updates")]
    public void Works_on_updates()
    {
        var schema = CreateSchema();

        ErrorAssert.Valid(schema.ValidateInsert(TestJson.Object("{}")));
        ErrorAssert.Valid(schema.ValidateUpdate(TestJson.Object("""{"a": 123, "b": "foo"}""")));
        ErrorAssert.Valid(schema.ValidateUpdate(TestJson.Object("{}")));

        var result = schema.ValidateUpdate(TestJson.Object("""{"a": 123}"""));

        ErrorAssert.Equal("""
            {"@entity": ["when updating, at least one of these fields must be non-empty: 'b', 'c'"]}
            """, result);
    }

    [Fact(DisplayName = "supports an 'else' clause")]
    public void Supports_an_else_clause()
    {
        var schema = CreateSchema(new ConditionalAtLeastOneOfCheck
        {
            IfField = "a",
            IfMatch = new FieldDefinition { Gt = 0 },
            ThenAtLeastOneOf = ["b", "c"],
            ElseMatch = new FieldDefinition { Ne = 0 },
            ElseThenAtLeastOneOf = ["c", "d"],
        }, withFieldD: true);

        var failing = schema.ValidateInsert(TestJson.Object("""{"a": -1}"""));
        ErrorAssert.Invalid(failing);
        Assert.Equal(["at least one of these fields must be non-empty: 'c', 'd'"], failing.Errors!.EntityErrors);

        var withD = schema.ValidateInsert(TestJson.Object("""{"a": -1, "d": "foo"}"""));
        Assert.Null(withD.Errors);
        ErrorAssert.Valid(withD);

        var zero = schema.ValidateInsert(TestJson.Object("""{"a": 0}"""));
        Assert.Null(zero.Errors);
        ErrorAssert.Valid(zero);
    }

    [Fact(DisplayName = "supports a custom error message")]
    public void Supports_a_custom_error_message()
    {
        var schema = CreateSchema(new ConditionalAtLeastOneOfCheck
        {
            IfField = "a",
            IfMatch = new FieldDefinition { Gt = 0 },
            ThenAtLeastOneOf = ["b", "c"],
            ThenErr = "must set one of %s if 'a' is like this",
            ElseMatch = new FieldDefinition { Ne = 0 },
            ElseThenAtLeastOneOf = ["c", "d"],
            ElseThenErr = "must set one of %s if 'a' is like that",
        }, withFieldD: false);

        var positive = schema.ValidateInsert(TestJson.Object("""{"a": 1}"""));
        ErrorAssert.Invalid(positive);
        Assert.Equal(["must set one of 'b', 'c' if 'a' is like this"], positive.Errors!.EntityErrors);

        var negative = schema.ValidateInsert(TestJson.Object("""{"a": -1}"""));
        ErrorAssert.Invalid(negative);
        Assert.Equal(["must set one of 'c', 'd' if 'a' is like that"], negative.Errors!.EntityErrors);
    }

    private static EntitySchema CreateSchema() =>
        CreateSchema(new ConditionalAtLeastOneOfCheck
        {
            IfField = "a",
            IfMatch = new FieldDefinition { Gt = 0 },
            ThenAtLeastOneOf = ["b", "c"],
        }, withFieldD: false);

    private static EntitySchema CreateSchema(ConditionalAtLeastOneOfCheck check, bool withFieldD)
    {
        List<FieldDefinition> fields =
        [
            new FieldDefinition { Name = "a", Type = FieldType.Number },
            new FieldDefinition { Name = "b", Type = FieldType.String },
            new FieldDefinition { Name = "c", Type = FieldType.String },
        ];
        if (withFieldD)
        {
            fields.Add(new FieldDefinition { Name = "d", Type = FieldType.String });
        }

        return EntitySchema.Create(new SchemaDefinition { Fields = fields, EntityChecks = [check] });
    }
}
