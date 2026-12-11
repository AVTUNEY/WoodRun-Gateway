namespace WoodRun.Schema.Tests.Shorthands;

public sealed class ShorthandFieldsTests
{
    [Fact(DisplayName = "converts fields")]
    public void Converts_fields()
    {
        var schema = EntitySchema.Create(new SchemaDefinition
        {
            Name = "test",
            Fields = [new FieldDefinition { Name = "name", Type = FieldType.String }],
            ShorthandFields =
            [
                new ShorthandField
                {
                    Field = new FieldDefinition { Name = "username", Type = FieldType.String },
                    Expand = static value => new JsonObject { ["name"] = value?.DeepClone() },
                },
            ],
        });

        var result = schema.ProcessAutoFields(TestJson.Object("""{ "username": "test1" }"""), ProcessContext.Insert);

        TestJson.Equal("""{ "name": "test1" }""", result.Data);
    }

    [Fact(DisplayName = "takes precedence")]
    public void Takes_precedence()
    {
        var schema = CreatePrecedenceSchema();
        var input = TestJson.Object("""
            { "shorthand_A": "test1", "field_A": "ignored", "shorthand_B": "test2", "field_B": { "x": "ignored" } }
            """);

        var result = schema.ProcessAutoFields(input, ProcessContext.Insert);

        TestJson.Equal("""{ "field_A": "test1", "field_B": { "x": "test2" } }""", result.Data);

        var nullInput = TestJson.Object("""
            { "shorthand_A": "overwritten-1", "field_A": null, "shorthand_B": "overwritten-2", "field_B": { "x": null } }
            """);

        var nullResult = schema.ProcessAutoFields(nullInput, ProcessContext.Insert);

        TestJson.Equal("""{ "field_A": "overwritten-1", "field_B": { "x": "overwritten-2" } }""", nullResult.Data);
    }

    [Fact(DisplayName = "can produce multiple fields")]
    public void Can_produce_multiple_fields()
    {
        var schema = CreateUsernameSchema();

        var result = schema.ProcessAutoFields(TestJson.Object("""{ "username": "test1" }"""), ProcessContext.Insert);

        TestJson.Equal("""{ "name": "test1", "address": "TEST1" }""", result.Data);
    }

    [Fact(DisplayName = "type checks")]
    public void Type_checks()
    {
        var schema = CreateUsernameSchema();

        var result = schema.ProcessAutoFields(TestJson.Object("""{ "username": 123 }"""), ProcessContext.Insert);

        Assert.Null(result.Data);
        ErrorAssert.Equal("""{ "username": "expected a string" }""", result.Errors);
    }

    [Fact(DisplayName = "accepts arrays")]
    public void Accepts_arrays()
    {
        var schema = CreateUserArraySchema();

        var result = schema.ProcessAutoFields(TestJson.Object("""{ "user": ["luigi", "land"] }"""), ProcessContext.Insert);

        TestJson.Equal("""{ "name": "luigi", "address": "land" }""", result.Data);
    }

    [Fact(DisplayName = "type checks arrays")]
    public void Type_checks_arrays()
    {
        var schema = CreateUserArraySchema();

        var result = schema.ProcessAutoFields(TestJson.Object("""{ "user": "luigi,land" }"""), ProcessContext.Insert);

        Assert.Null(result.Data);
        ErrorAssert.Equal("""{ "user": "expected an array" }""", result.Errors);
    }

    private static EntitySchema CreatePrecedenceSchema() =>
        EntitySchema.Create(new SchemaDefinition
        {
            Name = "test",
            Fields =
            [
                new FieldDefinition { Name = "field_A", Type = FieldType.String },
                new FieldDefinition
                {
                    Name = "field_B",
                    Type = FieldType.Record,
                    Fields = [new FieldDefinition { Name = "x", Type = FieldType.String }],
                },
            ],
            ShorthandFields =
            [
                new ShorthandField
                {
                    Field = new FieldDefinition { Name = "shorthand_A", Type = FieldType.String },
                    Expand = static value => new JsonObject { ["field_A"] = value?.DeepClone() },
                },
                new ShorthandField
                {
                    Field = new FieldDefinition { Name = "shorthand_B", Type = FieldType.String },
                    Expand = static value => new JsonObject { ["field_B"] = new JsonObject { ["x"] = value?.DeepClone() } },
                },
            ],
        });

    private static EntitySchema CreateUsernameSchema() =>
        CreateNameAddressSchema(new ShorthandField
        {
            Field = new FieldDefinition { Name = "username", Type = FieldType.String },
            Expand = static value => new JsonObject
            {
                ["name"] = value?.DeepClone(),
                ["address"] = value!.GetValue<string>().ToUpperInvariant(),
            },
        });

    private static EntitySchema CreateUserArraySchema() =>
        CreateNameAddressSchema(new ShorthandField
        {
            Field = new FieldDefinition
            {
                Name = "user",
                Type = FieldType.Array,
                Elements = new FieldDefinition { Type = FieldType.String },
            },
            Expand = static value => new JsonObject
            {
                ["name"] = ElementOr(value, 0, "mario"),
                ["address"] = ElementOr(value, 1, "world"),
            },
        });

    private static JsonNode ElementOr(JsonNode? value, int index, string fallback) =>
        value!.AsArray().ElementAtOrDefault(index)?.DeepClone() ?? JsonValue.Create(fallback);

    private static EntitySchema CreateNameAddressSchema(ShorthandField shorthand) =>
        EntitySchema.Create(new SchemaDefinition
        {
            Name = "test",
            Fields =
            [
                new FieldDefinition { Name = "name", Type = FieldType.String },
                new FieldDefinition { Name = "address", Type = FieldType.String },
            ],
            ShorthandFields = [shorthand],
        });
}
