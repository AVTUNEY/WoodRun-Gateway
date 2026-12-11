using WoodRun.Schema.Engine;

namespace WoodRun.Schema.Tests.Validate;

public sealed class ValidateTypeTests
{
    private static readonly string[] _validatorsOrder =
    [
        "eq",
        "ne",
        "not_one_of",
        "one_of",
        "gt",
        "timestamp",
        "uuid",
        "is_regex",
        "between",
        "len_eq",
        "len_min",
        "len_max",
        "starts_with",
        "not_match",
        "match_none",
        "match",
        "match_all",
        "match_any",
        "contains",
        "custom_validator",
        "mutually_exclusive_subsets",
    ];

    private static readonly FieldType[] _typesWithoutCoverage = [FieldType.Unset, FieldType.Any, FieldType.Unknown, FieldType.Foreign];

    [Fact(DisplayName = "orders validators")]
    public void Orders_validators()
    {
        Assert.Equal(_validatorsOrder.Length, ValidatorPipeline.Names.Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(_validatorsOrder, ValidatorPipeline.Names);
    }

    [Fact(DisplayName = "fails if given no input")]
    public void Fails_if_given_no_input()
    {
        var schema = EntitySchema.Create(new SchemaDefinition { Fields = [] });

        Assert.Throws<ArgumentNullException>(() => schema.Validate(null!));
    }

    [Fact(DisplayName = "fails if given a bad field type")]
    public void Fails_if_given_a_bad_field_type()
    {
        var schema = Single(new FieldDefinition { Name = "foo", Type = FieldType.Unknown, UnknownTypeName = "typo" });

        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"foo": "foo"}""")));
    }

    [Fact(DisplayName = "makes sure all types run validators")]
    public void Makes_sure_all_types_run_validators()
    {
        var number = new FieldDefinition { Type = FieldType.Number };
        (FieldDefinition Field, string Value)[] cases =
        [
            (new FieldDefinition { Type = FieldType.Array, Elements = number, LenEq = 2 }, "[10, 20, 30]"),
            (new FieldDefinition { Type = FieldType.Set, Elements = number, LenEq = 2 }, "[10, 20, 30]"),
            (new FieldDefinition { Type = FieldType.String, LenEq = 2 }, "\"foo\""),
            (new FieldDefinition { Type = FieldType.Number, Between = new NumberRange(1, 3) }, "4"),
            (new FieldDefinition { Type = FieldType.Integer, Between = new NumberRange(1, 3) }, "4"),
            (new FieldDefinition { Type = FieldType.Map }, "\"fail\""),
            (new FieldDefinition { Type = FieldType.Record }, "\"fail\""),
            (new FieldDefinition { Type = FieldType.Boolean }, "\"fail\""),
            (new FieldDefinition { Type = FieldType.Json, JsonSchema = new JsonSchemaOptions { Inline = InlineStringSchema } }, "123"),
        ];

        foreach (var (field, value) in cases)
        {
            var schema = Single(field with { Name = "x" });
            var result = schema.Validate(new JsonObject { ["x"] = TestJson.Node(value) });
            var caseMessage = "Error case: " + field.Type;
            Assert.False(result.IsValid, caseMessage);
            Assert.True(result.Errors!.ContainsKey("x"), caseMessage);
        }

        AssertAllTypesCovered([.. cases.Select(static testCase => testCase.Field.Type)]);
    }

    [Fact(DisplayName = "validates an integer")]
    public void Validates_an_integer()
    {
        var schema = Single(new FieldDefinition { Name = "f", Type = FieldType.Integer });

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": 123}""")));
        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": 0}""")));
        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": -123}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": 0.5}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": -0.5}""")));
        ErrorAssert.Invalid(schema.Validate(WithNumber(double.PositiveInfinity)));
        ErrorAssert.Invalid(schema.Validate(WithNumber(double.NegativeInfinity)));
        ErrorAssert.Invalid(schema.Validate(WithNumber(double.PositiveInfinity)));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": "123"}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": "foo"}""")));
    }

    [Fact(DisplayName = "validates a number")]
    public void Validates_a_number()
    {
        var schema = Single(new FieldDefinition { Name = "f", Type = FieldType.Number });

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": 123}""")));
        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": 0}""")));
        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": -123}""")));
        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": 0.5}""")));
        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": -0.5}""")));
        ErrorAssert.Valid(schema.Validate(WithNumber(double.PositiveInfinity)));
        ErrorAssert.Valid(schema.Validate(WithNumber(double.NegativeInfinity)));
        ErrorAssert.Valid(schema.Validate(WithNumber(double.PositiveInfinity)));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": "123"}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": "foo"}""")));
    }

    [Fact(DisplayName = "validates a boolean")]
    public void Validates_a_boolean()
    {
        var schema = Single(new FieldDefinition { Name = "f", Type = FieldType.Boolean });

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": true}""")));
        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": false}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": 0}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": 1}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": "true"}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": "false"}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": "foo"}""")));
    }

    private static CheckResult InlineStringSchema(JsonNode? value) =>
        value is JsonValue json && json.TryGetValue<string>(out _)
            ? CheckResult.Ok
            : CheckResult.Fail("wrong type: expected string, got number");

    private static void AssertAllTypesCovered(IReadOnlyList<FieldType> covered)
    {
        foreach (var type in Enum.GetValues<FieldType>().Except(_typesWithoutCoverage))
        {
            Assert.True(covered.Contains(type), "type '" + type + "' not covered");
        }
    }

    private static JsonObject WithNumber(double value) => new() { ["f"] = JsonValue.Create(value) };

    private static EntitySchema Single(FieldDefinition field) => EntitySchema.Create(new SchemaDefinition { Fields = [field] });
}
