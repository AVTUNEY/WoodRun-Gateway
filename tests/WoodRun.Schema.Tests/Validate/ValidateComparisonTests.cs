namespace WoodRun.Schema.Tests.Validate;

public sealed class ValidateComparisonTests
{
    [Fact(DisplayName = "validates a range with 'between'")]
    public void Validates_a_range_with_between()
    {
        var schema = Single(new FieldDefinition { Name = "a_number", Type = FieldType.Number, Between = new NumberRange(9.5, 20.5) });

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"a_number": 15}""")));
        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"a_number": 10}""")));
        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"a_number": 20}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"a_number": 9.4}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"a_number": 20.9}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"a_number": "wat"}""")));
    }

    [Fact(DisplayName = "forces a value with 'eq'")]
    public void Forces_a_value_with_eq()
    {
        var schema = Single(new FieldDefinition { Name = "a_number", Type = FieldType.Number, Eq = 9 });

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"a_number": 9}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"a_number": 8}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"a_number": "wat"}""")));
    }

    [Fact(DisplayName = "'eq' accepts false")]
    public void Eq_accepts_false()
    {
        var schema = Single(new FieldDefinition { Name = "a_boolean", Type = FieldType.Boolean, Eq = false });

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"a_boolean": false}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"a_boolean": true}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"a_boolean": "false"}""")));
    }

    [Fact(DisplayName = "'eq' accepts null")]
    public void Eq_accepts_null()
    {
        var schema = Single(new FieldDefinition { Name = "a_boolean", Type = FieldType.Boolean, Eq = Literal.Null });

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"a_boolean": null}""")));
        ErrorAssert.Valid(schema.Validate(TestJson.Object("{}")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"a_boolean": "null"}""")));
    }

    [Fact(DisplayName = "'eq' returns custom error message for null value")]
    public void Eq_returns_custom_error_message_for_null_value()
    {
        var schema = Single(NullArray() with { Eq = Literal.Null, Err = "cannot set value for this field" });

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"a_null_array": null}""")));
        var result = schema.Validate(TestJson.Object("""{"a_null_array": ["foo"]}"""));
        ErrorAssert.Invalid(result);
        Assert.Equal("cannot set value for this field", result.Errors!.GetMessage("a_null_array"));
    }

    [Fact(DisplayName = "'eq' returns default error message if no custom message is given")]
    public void Eq_returns_default_error_message_if_no_custom_message_is_given() => AssertEqNullDefaultMessage();

    [Fact(DisplayName = "'eq' returns custom error message for non-null values")]
    public void Eq_returns_custom_error_message_for_non_null_values()
    {
        var schema = Single(new FieldDefinition
        {
            Name = "a_field",
            Type = FieldType.String,
            Eq = "foo",
            Err = "can only set this field to 'foo'",
        });

        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"a_field": null}""")));
        var result = schema.Validate(TestJson.Object("""{"a_field": "bar"}"""));
        ErrorAssert.Invalid(result);
        Assert.Equal("can only set this field to 'foo'", result.Errors!.GetMessage("a_field"));
    }

    [Fact(DisplayName = "'ne' returns custom error message for null value")]
    public void Ne_returns_custom_error_message_for_null_value()
    {
        var schema = Single(NullArray() with { Ne = Literal.Null, Err = "cannot set this field to null" });

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"a_null_array": ["foo"]}""")));
        var result = schema.Validate(TestJson.Object("""{"a_null_array": null}"""));
        ErrorAssert.Invalid(result);
        Assert.Equal("cannot set this field to null", result.Errors!.GetMessage("a_null_array"));
    }

    [Fact(DisplayName = "'ne' returns custom error message for non-null values")]
    public void Ne_returns_custom_error_message_for_non_null_values()
    {
        var schema = Single(new FieldDefinition
        {
            Name = "a_field",
            Type = FieldType.String,
            Ne = "foo",
            Err = "cannot set this field to 'foo'",
        });

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"a_field": null}""")));
        var result = schema.Validate(TestJson.Object("""{"a_field": "foo"}"""));
        ErrorAssert.Invalid(result);
        Assert.Equal("cannot set this field to 'foo'", result.Errors!.GetMessage("a_field"));
    }

    [Fact(DisplayName = "'ne' returns default error message if no custom message is given")]
    public void Ne_returns_default_error_message_if_no_custom_message_is_given()
    {
        var schema = Single(new FieldDefinition { Name = "a_field", Type = FieldType.String, Ne = "foo" });

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"a_field": null}""")));
        var result = schema.Validate(TestJson.Object("""{"a_field": "foo"}"""));
        ErrorAssert.Invalid(result);
        Assert.Equal("value must not be foo", result.Errors!.GetMessage("a_field"));
    }

    [Fact(DisplayName = "'eq' returns default error message if no custom message is given")]
    public void Eq_returns_default_error_message_if_no_custom_message_is_given_2() => AssertEqNullDefaultMessage();

    [Fact(DisplayName = "forces a value with 'gt'")]
    public void Forces_a_value_with_gt()
    {
        var schema = Single(new FieldDefinition { Name = "a_number", Type = FieldType.Number, Gt = 5 });

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"a_number": 6}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"a_number": 5}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"a_number": 4}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"a_number": "wat"}""")));
    }

    [Fact(DisplayName = "validates arrays with 'contains'")]
    public void Validates_arrays_with_contains()
    {
        var schema = Single(new FieldDefinition
        {
            Name = "pirate",
            Type = FieldType.Array,
            Elements = new FieldDefinition { Type = FieldType.String },
            Contains = "arrr",
        });

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"pirate": ["aye", "arrr", "treasure"]}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"pirate": ["let's do our taxes", "please"]}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"pirate": []}""")));
    }

    [Fact(DisplayName = "validates a timestamp with 'timestamp'")]
    public void Validates_a_timestamp_with_timestamp()
    {
        var schema = Single(new FieldDefinition { Name = "a_number", Type = FieldType.Number, Timestamp = true });

        foreach (var valid in (string[])["1", "1234567890", "9876543210"])
        {
            ErrorAssert.Valid(schema.Validate(TestJson.Object($$"""{"a_number": {{valid}}}""")));
        }

        foreach (var invalid in (string[])["-1", "0", "\"wat\""])
        {
            ErrorAssert.Invalid(schema.Validate(TestJson.Object($$"""{"a_number": {{invalid}}}""")));
        }
    }

    [Fact(DisplayName = "validates the shape of UUIDs with 'uuid'")]
    public void Validates_the_shape_of_UUIDs_with_uuid()
    {
        var schema = Single(new FieldDefinition { Name = "f", Type = FieldType.String, Uuid = true });

        (bool IsValid, string Value)[] cases =
        [
            (true, "cbb297c0-a956-486d-ad1d-f9b42df9465a"),
            (true, "cbb297c0-a956-486d-dd1d-f9b42df9465a"),
            (true, "00000000-0000-0000-0000-000000000000"),
            (false, "cbb297c0-a956-486d-ad1d-f9bZZZZZZZZZ"),
            (false, "cbb297c0a956486dad1df9b42df9465a"),
        ];

        foreach (var (isValid, value) in cases)
        {
            var result = schema.Validate(new JsonObject { ["f"] = value });
            Assert.True(isValid == result.IsValid, value);
        }
    }

    [Fact(DisplayName = "validates mutually exclusive set values")]
    public void Validates_mutually_exclusive_set_values()
    {
        var schema = Single(new FieldDefinition
        {
            Name = "f",
            Type = FieldType.Array,
            Elements = new FieldDefinition { Type = FieldType.String, OneOf = ["v1", "v2", "v3", "v4"] },
            MutuallyExclusiveSubsets = [["v1", "v3"], ["v2", "v4"]],
        });

        (bool IsValid, string Value)[] cases =
        [
            (true, "[]"),
            (true, """["v1"]"""),
            (true, """["v2"]"""),
            (true, """["v1", "v3"]"""),
            (true, """["v2", "v4"]"""),
            (false, """["v1", "v2"]"""),
            (false, """["v1", "v4"]"""),
            (false, """["v3", "v2"]"""),
            (false, """["v3", "v4"]"""),
        ];

        foreach (var (isValid, value) in cases)
        {
            var result = schema.Validate(new JsonObject { ["f"] = TestJson.Node(value) });
            Assert.True(isValid == result.IsValid, value);
        }
    }

    private static void AssertEqNullDefaultMessage()
    {
        var schema = Single(NullArray() with { Eq = Literal.Null });

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"a_null_array": null}""")));
        var result = schema.Validate(TestJson.Object("""{"a_null_array": ["foo"]}"""));
        ErrorAssert.Invalid(result);
        Assert.Equal("value must be null", result.Errors!.GetMessage("a_null_array"));
    }

    private static FieldDefinition NullArray() => new()
    {
        Name = "a_null_array",
        Type = FieldType.Array,
        Elements = new FieldDefinition { Type = FieldType.String },
    };

    private static EntitySchema Single(FieldDefinition field) => EntitySchema.Create(new SchemaDefinition { Fields = [field] });
}
