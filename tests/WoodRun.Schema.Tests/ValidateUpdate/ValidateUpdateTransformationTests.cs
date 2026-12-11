namespace WoodRun.Schema.Tests.ValidateUpdate;

public sealed class ValidateUpdateTransformationTests
{
    [Theory]
    [InlineData(SchemaKinds.Schema)]
    [InlineData(SchemaKinds.Subschema)]
    public void Test_mutually_required_checks_specified_by_transformations(string kind)
    {
        var schema = SchemaKinds.Create(kind, new SchemaDefinition
        {
            Fields =
            [
                new FieldDefinition { Name = "name", Type = FieldType.String, Required = true },
                .. StringFields("a1", "a2", "a3"),
            ],
            Transformations = [EmptyTransformation(["a2"]), EmptyTransformation(["a1", "a3"])],
        });

        var result = schema.ValidateUpdate(TestJson.Object("""{"name": "test", "a1": "foo"}"""));
        ErrorAssert.Invalid(result);
        Assert.Equal("all or none of these fields must be set: 'a1', 'a3'", result.Errors!.EntityErrors[0]);

        ValidWithoutErrors(schema.ValidateUpdate(TestJson.Object("""{"a2": "foo"}""")));

        result = schema.ValidateUpdate(
            TestJson.Object("""{"a1": "aaa", "a2": "bbb", "a3": "ccc", "a4": "ddd"}"""),
            TestJson.Object("""{"a1": "foo"}"""));
        ErrorAssert.Invalid(result);
        Assert.Equal("all or none of these fields must be set: 'a1', 'a3'", result.Errors!.EntityErrors[0]);
    }

    [Theory]
    [InlineData(SchemaKinds.Schema)]
    [InlineData(SchemaKinds.Subschema)]
    public void Test_mutually_required_checks_specified_by_transformations_with_needs(string kind)
    {
        var schema = SchemaKinds.Create(kind, new SchemaDefinition
        {
            Fields = StringFields("a1", "a2", "a3", "a4"),
            Transformations = [EmptyTransformation(["a2"]), EmptyTransformation(["a1", "a3"], ["a4"])],
        });

        var result = schema.ValidateUpdate(TestJson.Object("""{"a1": "foo"}"""));
        ErrorAssert.Invalid(result);
        Assert.Equal("all or none of these fields must be set: 'a1', 'a3', 'a4'", result.Errors!.EntityErrors[0]);

        ValidWithoutErrors(schema.ValidateUpdate(
            TestJson.Object("""{"a1": "foo", "a3": "bar", "a4": "car"}"""),
            TestJson.Object("""{"a1": "foo", "a3": "bar"}""")));

        ValidWithoutErrors(schema.ValidateUpdate(TestJson.Object("""{"a2": "foo"}""")));
    }

    private static void ValidWithoutErrors(ValidationResult result)
    {
        ErrorAssert.Valid(result);
        Assert.Null(result.Errors);
    }

    private static FieldDefinition[] StringFields(params string[] names) =>
        [.. names.Select(static name => new FieldDefinition { Name = name, Type = FieldType.String })];

    private static Transformation EmptyTransformation(IReadOnlyList<string> input, IReadOnlyList<string>? needs = null) =>
        new()
        {
            Input = input,
            Needs = needs,
            OnWrite = static _ => TransformResult.Ok([]),
        };
}
