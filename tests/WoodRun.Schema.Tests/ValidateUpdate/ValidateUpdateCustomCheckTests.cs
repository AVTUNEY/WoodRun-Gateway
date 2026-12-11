namespace WoodRun.Schema.Tests.ValidateUpdate;

public sealed class ValidateUpdateCustomCheckTests
{
    private const string OhNo = "oh no";

    [Fact(DisplayName = "test custom entity checks")]
    public void Test_custom_entity_checks()
    {
        var schema = CustomCheckSchema();

        ValidWithoutErrors(schema.ValidateUpdate(TestJson.Object("""{"aaa": "bar", "bbb": "foo", "ccc": 42}""")));
        ValidWithoutErrors(schema.ValidateUpdate(TestJson.Object("""{"aaa": null, "bbb": "foo", "ccc": 42}""")));

        var result = schema.Validate(TestJson.Object("""{"aaa": null, "bbb": "foo"}"""));
        ErrorAssert.Invalid(result);
        Assert.Equal("field required for entity check", result.Errors!.GetMessage("ccc"));

        result = schema.ValidateUpdate(TestJson.Object("""{"aaa": null, "bbb": "foo"}"""));
        ErrorAssert.Invalid(result);
        Assert.Equal("field required for entity check when updating", result.Errors!.GetMessage("ccc"));

        ValidWithoutErrors(schema.ValidateUpdate(TestJson.Object("""{"aaa": null}""")));

        result = schema.ValidateUpdate(TestJson.Object("""{"bbb": "foo", "ccc": 43}"""));
        ErrorAssert.Invalid(result);
        Assert.Equal(OhNo, result.Errors!.EntityErrors[0]);

        result = schema.ValidateUpdate(TestJson.Object("""{"bbb": "foooo", "ccc": 42}"""));
        ErrorAssert.Invalid(result);
        Assert.Equal(OhNo, result.Errors!.EntityErrors[0]);
    }

    [Fact(DisplayName = "does not run an entity check if fields have errors")]
    public void Does_not_run_an_entity_check_if_fields_have_errors()
    {
        var schema = InvalidFieldsSchema();

        var result = schema.ValidateUpdate(TestJson.Object("""{"aaa": "bar", "bbb": "foo", "ccc": 42}"""));
        AssertFieldErrorsWithoutEntityError(result);

        result = schema.Validate(TestJson.Object("""{"aaa": null, "bbb": "foo", "ccc": 42}"""));
        AssertFieldErrorsWithoutEntityError(result);

        result = schema.Validate(TestJson.Object("""{"bbb": "AAAAAAAA", "ccc": 9}"""));
        ErrorAssert.Invalid(result);
        Assert.Equal(OhNo, result.Errors!.EntityErrors[0]);

        ValidWithoutErrors(schema.Validate(TestJson.Object("""{"bbb": "12345678", "ccc": 2}""")));
    }

    [Fact(DisplayName = "run an entity check with flag 'run_with_missing_fields'")]
    public void Run_an_entity_check_with_flag_run_with_missing_fields()
    {
        var schema = MissingFieldsSchema();

        var result = schema.ValidateUpdate(TestJson.Object("""{"bbb": "foo", "ccc": 42}"""));
        Assert.False(result.Errors!.ContainsKey("aaa"));
        AssertFieldErrorsWithoutEntityError(result);

        result = schema.ValidateUpdate(TestJson.Object("""{"aaa": "xxx", "bbb": "foo", "ccc": 42}"""));
        Assert.Equal("length must be at least 4", result.Errors!.GetMessage("aaa"));
        AssertFieldErrorsWithoutEntityError(result);

        result = schema.ValidateUpdate(TestJson.Object("""{"aaa": "xxxxxxxx", "bbb": "12345678", "ccc": 2}"""));
        ErrorAssert.Invalid(result);
        Assert.True(result.Errors!.ContainsKey(ErrorTree.EntityKey));
        Assert.Equal(OhNo, result.Errors.EntityErrors[0]);

        ValidWithoutErrors(schema.ValidateUpdate(TestJson.Object("""{"bbb": "12345678", "ccc": 2}""")));
        ValidWithoutErrors(schema.ValidateUpdate(TestJson.Object("""{"aaa": "abcd", "bbb": "12345678", "ccc": 2}""")));
    }

    private static void AssertFieldErrorsWithoutEntityError(ValidationResult result)
    {
        ErrorAssert.Invalid(result);
        Assert.Equal("length must be at least 8", result.Errors!.GetMessage("bbb"));
        Assert.Equal("value should be between 0 and 10", result.Errors.GetMessage("ccc"));
        Assert.False(result.Errors.ContainsKey(ErrorTree.EntityKey));
    }

    private static void ValidWithoutErrors(ValidationResult result)
    {
        ErrorAssert.Valid(result);
        Assert.Null(result.Errors);
    }

    private static EntitySchema CustomCheckSchema() =>
        EntitySchema.Create(new SchemaDefinition
        {
            Fields =
            [
                new FieldDefinition { Name = "aaa", Type = FieldType.String },
                new FieldDefinition { Name = "bbb", Type = FieldType.String },
                new FieldDefinition { Name = "ccc", Type = FieldType.Number },
            ],
            EntityChecks = [new CustomEntityCheck(["bbb", "ccc"], static entity => FooAnd42(entity))],
        });

    private static EntitySchema InvalidFieldsSchema() =>
        EntitySchema.Create(new SchemaDefinition
        {
            Fields =
            [
                new FieldDefinition { Name = "aaa", Type = FieldType.String },
                new FieldDefinition { Name = "bbb", Type = FieldType.String, LenMin = 8 },
                new FieldDefinition { Name = "ccc", Type = FieldType.Number, Between = new NumberRange(0, 10) },
            ],
            EntityChecks = [new CustomEntityCheck(["bbb", "ccc"], static entity => DigitsAnd2(entity))],
        });

    private static EntitySchema MissingFieldsSchema() =>
        EntitySchema.Create(new SchemaDefinition
        {
            Fields =
            [
                new FieldDefinition { Name = "aaa", Type = FieldType.String, LenMin = 4 },
                new FieldDefinition { Name = "bbb", Type = FieldType.String, LenMin = 8 },
                new FieldDefinition { Name = "ccc", Type = FieldType.Number, Between = new NumberRange(0, 10) },
            ],
            EntityChecks =
            [
                new CustomEntityCheck(["aaa", "bbb", "ccc"], static entity => AbcdThenDigitsAnd2(entity))
                {
                    RunWithMissingFields = true,
                },
            ],
        });

    private static CheckResult FooAnd42(JsonObject entity)
    {
        Assert.False(entity.ContainsKey("aaa"));
        return IsString(entity["bbb"], "foo") && IsNumber(entity["ccc"], 42) ? CheckResult.Ok : CheckResult.Fail(OhNo);
    }

    private static CheckResult DigitsAnd2(JsonObject entity)
    {
        Assert.False(entity.ContainsKey("aaa"));
        return IsString(entity["bbb"], "12345678") && IsNumber(entity["ccc"], 2) ? CheckResult.Ok : CheckResult.Fail(OhNo);
    }

    private static CheckResult AbcdThenDigitsAnd2(JsonObject entity)
    {
        if (entity["aaa"] is not null && !IsString(entity["aaa"], "abcd"))
        {
            return CheckResult.Fail(OhNo);
        }

        return IsString(entity["bbb"], "12345678") && IsNumber(entity["ccc"], 2) ? CheckResult.Ok : CheckResult.Fail(OhNo);
    }

    private static bool IsString(JsonNode? node, string expected) =>
        node is JsonValue value && value.TryGetValue<string>(out var actual) && actual == expected;

    private static bool IsNumber(JsonNode? node, double expected) =>
        node is JsonValue value && value.TryGetValue<double>(out var actual) && actual == expected;
}
