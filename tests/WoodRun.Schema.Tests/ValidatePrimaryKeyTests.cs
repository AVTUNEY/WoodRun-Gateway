namespace WoodRun.Schema.Tests;

public sealed class ValidatePrimaryKeyTests
{
    [Fact(DisplayName = "validates primary keys")]
    public void Validates_primary_keys()
    {
        var schema = EntitySchema.Create(new SchemaDefinition
        {
            Fields =
            [
                new FieldDefinition { Name = "a", Type = FieldType.String },
                new FieldDefinition { Name = "b", Type = FieldType.Number },
                new FieldDefinition { Name = "c", Type = FieldType.Number, Default = 110 },
            ],
            PrimaryKey = ["a", "c"],
        });

        ErrorAssert.Valid(schema.ValidatePrimaryKey(TestJson.Object("""{"a": "hello", "c": 195}""")));
    }

    [Fact(DisplayName = "fails on missing required primary keys")]
    public void Fails_on_missing_required_primary_keys()
    {
        var result = SchemaWithRequiredC().ValidatePrimaryKey(TestJson.Object("""{"a": "hello"}"""));

        ErrorAssert.Invalid(result);
        Assert.True(result.Errors!.ContainsKey("c"));
        Assert.Equal("missing primary key", result.Errors.GetMessage("c"));
    }

    [Fact(DisplayName = "fails on missing foreign primary keys")]
    public void Fails_on_missing_foreign_primary_keys()
    {
        var schema = SchemaWithForeignKey(new FieldDefinition { Name = "id", Type = FieldType.String });

        var result = schema.ValidatePrimaryKey(TestJson.Object("{}"));

        ErrorAssert.Invalid(result);
        Assert.Equal("missing primary key", result.Errors!.GetMessage("f"));
    }

    [Fact(DisplayName = "fails on bad foreign primary keys")]
    public void Fails_on_bad_foreign_primary_keys()
    {
        var schema = SchemaWithForeignKey(new FieldDefinition { Name = "id", Type = FieldType.String, Required = true });

        var result = schema.ValidatePrimaryKey(TestJson.Object("""{"f": {"id": null}}"""));

        ErrorAssert.Invalid(result);
        Assert.Equal("required field missing", result.Errors!.GetTree("f")?.GetMessage("id"));
    }

    [Fact(DisplayName = "accepts a null in foreign if a null fails on bad foreign primary keys")]
    public void Accepts_a_null_in_foreign_if_a_null_fails_on_bad_foreign_primary_keys()
    {
        var schema = SchemaWithForeignKey(new FieldDefinition { Name = "id", Type = FieldType.String, Required = true });

        var result = schema.ValidatePrimaryKey(TestJson.Object("""{"f": {"id": null}}"""));

        ErrorAssert.Invalid(result);
        Assert.Equal("required field missing", result.Errors!.GetTree("f")?.GetMessage("id"));
    }

    [Fact(DisplayName = "fails given non-primary keys")]
    public void Fails_given_non_primary_keys()
    {
        var result = SchemaWithRequiredC().ValidatePrimaryKey(TestJson.Object("""{"a": "hello", "b": 123, "c": 9}"""));

        ErrorAssert.Invalid(result);
        Assert.True(result.Errors!.ContainsKey("b"));
        Assert.Equal("not a primary key", result.Errors.GetMessage("b"));
    }

    [Fact(DisplayName = "fails given invalid keys")]
    public void Fails_given_invalid_keys()
    {
        var result = SchemaWithRequiredC().ValidatePrimaryKey(TestJson.Object("""{"a": "hello", "x": 123}"""));

        ErrorAssert.Invalid(result);
        Assert.True(result.Errors!.ContainsKey("x"));
        Assert.Equal("not a primary key", result.Errors.GetMessage("x"));
    }

    [Fact(DisplayName = "fails on missing non-required primary key")]
    public void Fails_on_missing_non_required_primary_key()
    {
        var schema = EntitySchema.Create(new SchemaDefinition
        {
            Fields =
            [
                new FieldDefinition { Name = "a", Type = FieldType.String },
                new FieldDefinition { Name = "b", Type = FieldType.Number },
                new FieldDefinition { Name = "c", Type = FieldType.Number },
            ],
            PrimaryKey = ["a", "c"],
        });

        ErrorAssert.Invalid(schema.ValidatePrimaryKey(TestJson.Object("""{"a": "hello"}""")));
    }

    private static EntitySchema SchemaWithRequiredC() =>
        EntitySchema.Create(new SchemaDefinition
        {
            Fields =
            [
                new FieldDefinition { Name = "a", Type = FieldType.String },
                new FieldDefinition { Name = "b", Type = FieldType.Number },
                new FieldDefinition { Name = "c", Type = FieldType.Number, Required = true },
            ],
            PrimaryKey = ["a", "c"],
        });

    private static EntitySchema SchemaWithForeignKey(FieldDefinition referencedId)
    {
        var registry = new SchemaRegistry();
        EntitySchema.Create(new SchemaDefinition
        {
            Name = "schema-test",
            PrimaryKey = ["id"],
            Fields = [referencedId],
        }, registry);

        return EntitySchema.Create(new SchemaDefinition
        {
            Name = "Test",
            Fields =
            [
                new FieldDefinition { Name = "f", Type = FieldType.Foreign, Reference = "schema-test" },
                new FieldDefinition { Name = "b", Type = FieldType.Number },
                new FieldDefinition { Name = "c", Type = FieldType.Number },
            ],
            PrimaryKey = ["f"],
        }, registry);
    }
}
