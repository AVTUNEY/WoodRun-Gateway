namespace WoodRun.Schema.Tests.Validate;

public sealed partial class ValidateCustomCheckTests
{
    [Fact(DisplayName = "fails on unknown fields")]
    public void Fails_on_unknown_fields()
    {
        var schema = EntitySchema.Create(RequiredNumberDefinition());

        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": 1, "k": "wat"}""")));
    }

    [Fact(DisplayName = "validates on unknown fields with value of null in data plane")]
    public void Validates_on_unknown_fields_with_value_of_null_in_data_plane()
    {
        var schema = EntitySchema.Create(RequiredNumberDefinition());
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": 1, "k": "wat"}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": 1, "k": null}""")));

        var dataPlane = new SchemaRegistry(new SchemaEnvironment { IsDataPlane = true });
        var dataPlaneSchema = EntitySchema.Create(RequiredNumberDefinition(), dataPlane);

        ErrorAssert.Valid(dataPlaneSchema.Validate(TestJson.Object("""{"f": 1, "k": null}""")));
    }

    [Fact(DisplayName = "runs a custom check with string error")]
    public void Runs_a_custom_check_with_string_error()
    {
        var errors = RunCustomCheckProducingError(CheckResult.Fail("passwords must match"));

        ErrorAssert.Equal("""{"@entity": ["passwords must match"]}""", errors);
    }

    [Fact(DisplayName = "runs a custom check with table keyed error")]
    public void Runs_a_custom_check_with_table_keyed_error()
    {
        var failure = new ErrorTree();
        failure.Set("password", "passwords must match");

        var errors = RunCustomCheckProducingError(CheckResult.Fail(failure));

        ErrorAssert.Equal("""{"password": "passwords must match"}""", errors);
    }

    [Fact(DisplayName = "runs a custom check with table numbered error")]
    public void Runs_a_custom_check_with_table_numbered_error()
    {
        var failure = new ErrorTree();
        failure.Set(1, "passwords must match");
        failure.Set(2, "a second error");

        var errors = RunCustomCheckProducingError(CheckResult.Fail(failure));

        ErrorAssert.Equal("""{"@entity": ["passwords must match", "a second error"]}""", errors);
    }

    [Fact(DisplayName = "runs a custom check with no message")]
    public void Runs_a_custom_check_with_no_message()
    {
        var errors = RunCustomCheckProducingError(CheckResult.Fail());

        ErrorAssert.Equal("""{"@entity": ["entity check failed"]}""", errors);
    }

    [Fact(DisplayName = "merges field and custom checks")]
    public void Merges_field_and_custom_checks()
    {
        var schema = EntitySchema.Create(new SchemaDefinition
        {
            Fields =
            [
                new FieldDefinition { Name = "fail1", Type = FieldType.String, Match = new LuaPattern("aaa", ContainsAaa()) },
                new FieldDefinition { Name = "fail2", Type = FieldType.String, Match = new LuaPattern("bbb", ContainsBbb()) },
            ],
            Check = static _ => CheckResult.Fail(MergedCheckErrors()),
        });

        var result = schema.Validate(TestJson.Object("""{"fail1": "ccc", "fail2": "ddd"}"""));

        ErrorAssert.Invalid(result);
        Assert.Equal(["a generic check error", "another generic check error"], result.Errors!.EntityErrors);
        Assert.Equal("invalid value: ccc", result.Errors.GetMessage("fail1"));
        Assert.Equal("my own field error", result.Errors.GetMessage("fail2"));
    }

    [Fact(DisplayName = "can make a string from an error")]
    public void Can_make_a_string_from_an_error()
    {
        var schema = EntitySchema.Create(new SchemaDefinition
        {
            Fields = [new FieldDefinition { Name = "foo", Type = FieldType.Unknown, UnknownTypeName = "typo" }],
        });

        var result = schema.Validate(TestJson.Object("""{"foo": "foo"}"""));
        ErrorAssert.Invalid(result);
        Assert.Equal("invalid type: typo", result.Errors!.GetMessage("foo"));

        var message = result.Errors.ToErrorString();
        Assert.NotNull(message);
        Assert.Contains("foo", message, StringComparison.Ordinal);
        Assert.Equal("Validation error: foo: invalid type: typo", message);
    }

    [Fact(DisplayName = "produces no string when given no errors")]
    public void Produces_no_string_when_given_no_errors()
    {
        Assert.Null(new ErrorTree().ToErrorString());
        Assert.Null(ErrorTreeText.Format(null));
    }

    private static ErrorTree? RunCustomCheckProducingError(CheckResult failure)
    {
        var schema = EntitySchema.Create(new SchemaDefinition
        {
            Fields =
            [
                new FieldDefinition { Name = "password", Type = FieldType.String },
                new FieldDefinition { Name = "confirm_password", Type = FieldType.String },
            ],
            Check = entity => JsonNode.DeepEquals(entity["password"], entity["confirm_password"]) ? CheckResult.Ok : failure,
        });

        var matching = schema.Validate(TestJson.Object("""{"password": "123456", "confirm_password": "123456"}"""));
        Assert.Null(matching.Errors);
        ErrorAssert.Valid(matching);

        var mismatching = schema.Validate(TestJson.Object("""{"password": "123456", "confirm_password": "1234"}"""));
        ErrorAssert.Invalid(mismatching);
        return mismatching.Errors;
    }

    private static ErrorTree MergedCheckErrors()
    {
        var errors = new ErrorTree();
        errors.Set(1, "a generic check error");
        errors.Set(2, "another generic check error");
        errors.Set("fail2", "my own field error");
        return errors;
    }

    private static SchemaDefinition RequiredNumberDefinition() => new()
    {
        Fields = [new FieldDefinition { Name = "f", Type = FieldType.Number, Required = true }],
    };

    [GeneratedRegex("aaa")]
    private static partial Regex ContainsAaa();

    [GeneratedRegex("bbb")]
    private static partial Regex ContainsBbb();
}
