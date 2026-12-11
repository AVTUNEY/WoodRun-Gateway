namespace WoodRun.Schema.Tests;

public sealed class TransformTests
{
    [Theory]
    [InlineData(SchemaKinds.Schema)]
    [InlineData(SchemaKinds.Subschema)]
    public void Transforms_entity(string kind)
    {
        var schema = Create(kind, false, new Transformation { OnWrite = static args => NameResult(EntityName(args).ToUpperInvariant()) });

        var result = schema.Transform(TestJson.Object("""{ "name": "test1" }"""));

        AssertName("TEST1", result);
    }

    [Theory]
    [InlineData(SchemaKinds.Schema)]
    [InlineData(SchemaKinds.Subschema)]
    public void Transforms_entity_on_write_and_read(string kind)
    {
        var schema = Create(kind, false, new Transformation
        {
            OnWrite = static args => NameResult(EntityName(args).ToUpperInvariant()),
            OnRead = static args => NameResult(EntityName(args).ToLowerInvariant()),
        });

        var written = schema.Transform(TestJson.Object("""{ "name": "TeSt1" }"""));

        AssertName("TEST1", written);

        var read = schema.Transform(written.Data!, null, ProcessContext.Select);

        AssertName("test1", read);
    }

    [Theory]
    [InlineData(SchemaKinds.Schema)]
    [InlineData(SchemaKinds.Subschema)]
    public void Transforms_fields(string kind)
    {
        var schema = Create(kind, false, UpperNameTransformation());

        var result = schema.Transform(TestJson.Object("""{ "name": "test1" }"""));

        AssertName("TEST1", result);
    }

    [Theory]
    [InlineData(SchemaKinds.Schema)]
    [InlineData(SchemaKinds.Subschema)]
    public void Transforms_fields_on_write_and_read(string kind)
    {
        var schema = Create(kind, false, new Transformation
        {
            Input = ["name"],
            OnWrite = static args => NameResult(Text(args[0]).ToUpperInvariant()),
            OnRead = static args => NameResult(Text(args[0]).ToLowerInvariant()),
        });

        var written = schema.Transform(TestJson.Object("""{ "name": "TeSt1" }"""));

        AssertName("TEST1", written);

        var read = schema.Transform(written.Data!, null, ProcessContext.Select);

        AssertName("test1", read);
    }

    [Theory]
    [InlineData(SchemaKinds.Schema)]
    [InlineData(SchemaKinds.Subschema)]
    public void Transforms_fields_with_input_table(string kind)
    {
        var schema = Create(kind, false, UpperNameTransformation());

        var result = schema.Transform(TestJson.Object("""{ "name": "test1" }"""), TestJson.Object("""{ "name": "we have a value" }"""));

        AssertName("TEST1", result);
    }

    [Theory]
    [InlineData(SchemaKinds.Schema)]
    [InlineData(SchemaKinds.Subschema)]
    public void Skips_transformation_when_none_of_input_matches(string kind)
    {
        var schema = Create(kind, false, new Transformation
        {
            Input = ["non_existent"],
            OnWrite = static args => NameResult(Text(args[0]).ToUpperInvariant()),
        });

        var result = schema.Transform(TestJson.Object("""{ "name": "test1" }"""));

        AssertName("test1", result);
    }

    [Theory]
    [InlineData(SchemaKinds.Schema)]
    [InlineData(SchemaKinds.Subschema)]
    public void Skips_transformation_when_none_of_input_matches_using_input_table(string kind)
    {
        var schema = Create(kind, false, UpperNameTransformation());

        var result = schema.Transform(TestJson.Object("""{ "name": "test1" }"""), []);

        AssertName("test1", result);
    }

    [Theory]
    [InlineData(SchemaKinds.Schema)]
    [InlineData(SchemaKinds.Subschema)]
    public void Transforms_entity_with_multiple_transformations(string kind)
    {
        var schema = Create(
            kind,
            false,
            new Transformation { OnWrite = static args => NameResult("How are you " + EntityName(args)) },
            new Transformation { OnWrite = static args => NameResult(EntityName(args) + "?") });

        var result = schema.Transform(TestJson.Object("""{ "name": "Bob" }"""));

        AssertName("How are you Bob?", result);
    }

    [Theory]
    [InlineData(SchemaKinds.Schema)]
    [InlineData(SchemaKinds.Subschema)]
    public void Transforms_fields_with_multiple_transformations(string kind)
    {
        var schema = Create(
            kind,
            false,
            new Transformation { Input = ["name"], OnWrite = static args => NameResult("How are you " + Text(args[0])) },
            new Transformation { Input = ["name"], OnWrite = static args => NameResult(Text(args[0]) + "?") });

        var result = schema.Transform(TestJson.Object("""{ "name": "Bob" }"""));

        AssertName("How are you Bob?", result);
    }

    [Theory]
    [InlineData(SchemaKinds.Schema)]
    [InlineData(SchemaKinds.Subschema)]
    public void Transforms_any_field_not_just_those_given_as_an_input(string kind)
    {
        var schema = Create(kind, true, new Transformation
        {
            Input = ["name"],
            OnWrite = static args => TransformResult.Ok(new JsonObject { ["age"] = Text(args[0]).Length }),
        });

        var result = schema.Transform(TestJson.Object("""{ "name": "Bob" }"""));

        AssertName("Bob", result);
        TestJson.Equal("3", result.Data!["age"]);
    }

    [Theory]
    [InlineData(SchemaKinds.Schema)]
    [InlineData(SchemaKinds.Subschema)]
    public void Returns_error_if_entity_transformation_returns_an_error(string kind)
    {
        var schema = Create(kind, false, new Transformation { OnWrite = static _ => TransformResult.Fail("unable to transform entity") });

        var result = schema.Transform(TestJson.Object("""{ "name": "test1" }"""));

        Assert.Null(result.Data);
        Assert.Equal("transformation failed: unable to transform entity", result.Error);
    }

    [Theory]
    [InlineData(SchemaKinds.Schema)]
    [InlineData(SchemaKinds.Subschema)]
    public void Returns_error_if_transformation_returns_an_error(string kind)
    {
        var schema = Create(kind, false, new Transformation
        {
            Input = ["name"],
            OnWrite = static _ => TransformResult.Fail("unable to transform name"),
        });

        var result = schema.Transform(TestJson.Object("""{ "name": "test1" }"""));

        Assert.Null(result.Data);
        Assert.Equal("transformation failed: unable to transform name", result.Error);
    }

    [Theory]
    [InlineData(SchemaKinds.Schema)]
    [InlineData(SchemaKinds.Subschema)]
    public void Skips_transformation_if_needs_are_not_fulfilled(string kind)
    {
        var schema = Create(kind, true, new Transformation
        {
            Input = ["name"],
            Needs = ["age"],
            OnWrite = static args => NameResult(Text(args[0]).ToUpperInvariant()),
        });

        var result = schema.Transform(TestJson.Object("""{ "name": "test1" }"""));

        AssertName("test1", result);
    }

    [Theory]
    [InlineData(SchemaKinds.Schema)]
    [InlineData(SchemaKinds.Subschema)]
    public void Transforms_fields_with_needs_given_to_function(string kind)
    {
        var schema = Create(kind, true, new Transformation
        {
            Input = ["name"],
            Needs = ["age"],
            OnWrite = static args => NameResult(Text(args[0]) + " " + args[1]!.ToJsonString()),
        });

        var result = schema.Transform(TestJson.Object("""{ "name": "John", "age": 13 }"""));

        AssertName("John 13", result);
    }

    private static Transformation UpperNameTransformation() => new()
    {
        Input = ["name"],
        OnWrite = static args => NameResult(Text(args[0]).ToUpperInvariant()),
    };

    private static string Text(JsonNode? node) => node!.GetValue<string>();

    private static string EntityName(IReadOnlyList<JsonNode?> args) => Text(args[0]!["name"]);

    private static TransformResult NameResult(string name) => TransformResult.Ok(new JsonObject { ["name"] = name });

    private static void AssertName(string expected, TransformResult result)
    {
        Assert.NotNull(result.Data);
        Assert.Equal(expected, Text(result.Data["name"]));
    }

    private static EntitySchema Create(string kind, bool withAge, params Transformation[] transformations)
    {
        List<FieldDefinition> fields = [new FieldDefinition { Name = "name", Type = FieldType.String }];
        if (withAge)
        {
            fields.Add(new FieldDefinition { Name = "age", Type = FieldType.Integer });
        }

        return SchemaKinds.Create(kind, new SchemaDefinition
        {
            Name = "test",
            Fields = fields,
            Transformations = transformations,
        });
    }
}
