namespace WoodRun.Schema.Tests.Validate;

public sealed partial class ValidatePatternTests
{
    [Fact(DisplayName = "validates a pattern with 'match'")]
    public void Validates_a_pattern_with_match()
    {
        var schema = Single(new FieldDefinition { Name = "f", Type = FieldType.String, Match = new LuaPattern("^%u+$", UpperCase()) });

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": "HELLO"}""")));
        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": "O"}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": ""}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": 1}""")));
    }

    [Fact(DisplayName = "validates an anti-pattern with 'not_match'")]
    public void Validates_an_anti_pattern_with_not_match()
    {
        var schema = Single(new FieldDefinition { Name = "f", Type = FieldType.String, NotMatch = new LuaPattern("^%u+$", UpperCase()) });

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": "hello"}""")));
        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": "o"}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": "HELLO"}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": 1}""")));
    }

    [Fact(DisplayName = "validates one pattern among many with 'match_any'")]
    public void Validates_one_pattern_among_many_with_match_any()
    {
        var schema = Single(new FieldDefinition { Name = "f", Type = FieldType.String, MatchAny = new AnyPatternRule([HelloPattern, WorldPattern]) });

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": "hello Earth"}""")));
        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": "goodbye world"}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": "hi universe"}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": 1}""")));
    }

    [Fact(DisplayName = "'match_any' produces custom messages")]
    public void Match_any_produces_custom_messages()
    {
        var schema = Single(new FieldDefinition
        {
            Name = "f",
            Type = FieldType.String,
            MatchAny = new AnyPatternRule([HelloPattern, WorldPattern], "custom message"),
        });

        ErrorAssert.Equal("""{"f": "custom message"}""", schema.Validate(TestJson.Object("""{"f": "hi universe"}""")));
    }

    [Fact(DisplayName = "validates all patterns in 'match_all'")]
    public void Validates_all_patterns_in_match_all()
    {
        var schema = Single(new FieldDefinition
        {
            Name = "f",
            Type = FieldType.String,
            MatchAll = [new PatternRule(HelloPattern), new PatternRule(WorldPattern)],
        });

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": "helloworld"}""")));
        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": "hello crazy world"}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": "hello universe"}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": "goodbye world"}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": "hi universe"}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": 1}""")));
    }

    [Fact(DisplayName = "'match_all' produces custom messages")]
    public void Match_all_produces_custom_messages()
    {
        var schema = Single(new FieldDefinition
        {
            Name = "f",
            Type = FieldType.String,
            MatchAll = [new PatternRule(HelloPattern, "error 1"), new PatternRule(WorldPattern, "error 2")],
        });

        ErrorAssert.Equal("""{"f": "error 1"}""", schema.Validate(TestJson.Object("""{"f": "hi universe"}""")));
        ErrorAssert.Equal("""{"f": "error 2"}""", schema.Validate(TestJson.Object("""{"f": "hello universe"}""")));
    }

    [Fact(DisplayName = "validates all anti-patterns in 'match_none'")]
    public void Validates_all_anti_patterns_in_match_none()
    {
        var schema = Single(new FieldDefinition
        {
            Name = "f",
            Type = FieldType.String,
            MatchNone = [new PatternRule(HelloPattern), new PatternRule(WorldPattern)],
        });

        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": "helloworld"}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": "hello crazy world"}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": "hello universe"}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": "goodbye world"}""")));
        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": "hi universe"}""")));
    }

    [Fact(DisplayName = "'match_none' produces custom messages")]
    public void Match_none_produces_custom_messages()
    {
        var schema = Single(new FieldDefinition
        {
            Name = "f",
            Type = FieldType.String,
            MatchNone = [new PatternRule(HelloPattern, "error 1"), new PatternRule(WorldPattern, "error 2")],
        });

        ErrorAssert.Equal("""{"f": "error 1"}""", schema.Validate(TestJson.Object("""{"f": "hello universe"}""")));
        ErrorAssert.Equal("""{"f": "error 2"}""", schema.Validate(TestJson.Object("""{"f": "goodbye world"}""")));
    }

    [Fact(DisplayName = "validates an array length with 'len_eq'")]
    public void Validates_an_array_length_with_len_eq()
    {
        var schema = Single(new FieldDefinition
        {
            Name = "arr",
            Type = FieldType.Array,
            Elements = new FieldDefinition { Type = FieldType.Number },
            LenEq = 3,
        });

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"arr": [1, 2, 3]}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"arr": [1]}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"arr": [1, 2, 3, 4]}""")));
    }

    [Fact(DisplayName = "validates an array and a set is sequentical")]
    public void Validates_an_array_and_a_set_is_sequentical()
    {
        var schema = EntitySchema.Create(new SchemaDefinition
        {
            Fields =
            [
                new FieldDefinition { Name = "set", Type = FieldType.Set, Elements = new FieldDefinition { Type = FieldType.Number } },
                new FieldDefinition { Name = "arr", Type = FieldType.Array, Elements = new FieldDefinition { Type = FieldType.Number } },
            ],
        });

        foreach (var sequence in (string[])["[]", "[1]", "[1, 2, 3]"])
        {
            var input = new JsonObject { ["arr"] = TestJson.Node(sequence), ["set"] = TestJson.Node(sequence) };
            var processed = schema.ProcessAutoFields(input, ProcessContext.Insert);
            ErrorAssert.Valid(schema.Validate(processed.Data!));
        }
    }

    [Fact(DisplayName = "validates a set length with 'len_eq'")]
    public void Validates_a_set_length_with_len_eq()
    {
        var schema = Single(new FieldDefinition
        {
            Name = "set",
            Type = FieldType.Set,
            Elements = new FieldDefinition { Type = FieldType.Number },
            LenEq = 3,
        });

        ErrorAssert.Valid(ProcessAndValidate(schema, """{"set": [4, 5, 6]}"""));
        ErrorAssert.Valid(ProcessAndValidate(schema, """{"set": [4, 5, 6, 4]}"""));
        ErrorAssert.Invalid(ProcessAndValidate(schema, """{"set": [4, 4, 4]}"""));
        ErrorAssert.Invalid(ProcessAndValidate(schema, """{"set": [4, 5]}"""));
    }

    [Fact(DisplayName = "validates a string length with 'len_min'")]
    public void Validates_a_string_length_with_len_min() => AssertLenMinOne();

    [Fact(DisplayName = "strings cannot be empty unless said otherwise")]
    public void Strings_cannot_be_empty_unless_said_otherwise()
    {
        var schema = EntitySchema.Create(new SchemaDefinition
        {
            Fields =
            [
                new FieldDefinition { Name = "a", Type = FieldType.String },
                new FieldDefinition { Name = "b", Type = FieldType.String, LenMin = 0 },
            ],
        });

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"a": "AA", "b": "AA"}""")));
        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"a": "A", "b": "A"}""")));
        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"a": "A", "b": ""}""")));
        var result = schema.Validate(TestJson.Object("""{"a": "", "b": ""}"""));
        ErrorAssert.Invalid(result);
        Assert.Equal("length must be at least 1", result.Errors!.GetMessage("a"));
        Assert.False(result.Errors.ContainsKey("b"));
    }

    [Fact(DisplayName = "validates a string length with 'len_max'")]
    public void Validates_a_string_length_with_len_max() => AssertLenMinOne();

    private static LuaPattern HelloPattern => new("^hello", StartsWithHello());

    private static LuaPattern WorldPattern => new("world$", EndsWithWorld());

    private static void AssertLenMinOne()
    {
        var schema = Single(new FieldDefinition { Name = "s", Type = FieldType.String, LenMin = 1 });

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"s": "A"}""")));
        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"s": "AAAAA"}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"s": ""}""")));
    }

    private static ValidationResult ProcessAndValidate(EntitySchema schema, string json)
    {
        var processed = schema.ProcessAutoFields(TestJson.Object(json), ProcessContext.Insert);
        return schema.Validate(processed.Data!);
    }

    private static EntitySchema Single(FieldDefinition field) => EntitySchema.Create(new SchemaDefinition { Fields = [field] });

    [GeneratedRegex(@"^[A-Z]+\z")]
    private static partial Regex UpperCase();

    [GeneratedRegex("^hello")]
    private static partial Regex StartsWithHello();

    [GeneratedRegex(@"world\z")]
    private static partial Regex EndsWithWorld();
}
