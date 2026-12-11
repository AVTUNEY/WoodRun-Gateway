namespace WoodRun.Schema.Tests.Validate;

public sealed class ValidateCollectionTests
{
    [Fact(DisplayName = "ensures an array is a table")]
    public void Ensures_an_array_is_a_table()
    {
        var schema = Single(new FieldDefinition { Name = "f", Type = FieldType.Array, Elements = new FieldDefinition { Type = FieldType.String } });

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": []}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": "foo"}""")));
    }

    [Fact(DisplayName = "validates array elements")]
    public void Validates_array_elements() => AssertNumberElements(FieldType.Array);

    [Fact(DisplayName = "validates rules in array elements")]
    public void Validates_rules_in_array_elements()
    {
        var schema = Single(new FieldDefinition
        {
            Name = "f",
            Type = FieldType.Array,
            Elements = new FieldDefinition
            {
                Type = FieldType.String,
                OneOf = ["foo", "bar", "baz"],
                NotOneOf = ["forbidden", "also_forbidden"],
            },
        });

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": []}""")));
        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": ["foo"]}""")));
        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": ["baz", "foo"]}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": ["hello"]}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": ["foo", "hello", "foo"]}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": ["baz", "foo", "forbidden"]}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": ["baz", "foo", "also_forbidden"]}""")));
    }

    [Fact(DisplayName = "ensures a set is a table")]
    public void Ensures_a_set_is_a_table()
    {
        var schema = Single(new FieldDefinition { Name = "f", Type = FieldType.Set, Elements = new FieldDefinition { Type = FieldType.String } });

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": []}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": "foo"}""")));
    }

    [Fact(DisplayName = "validates set elements")]
    public void Validates_set_elements() => AssertNumberElements(FieldType.Set);

    [Fact(DisplayName = "validates set elements")]
    public void Validates_set_elements_2() => AssertNumberElements(FieldType.Set);

    [Fact(DisplayName = "ensures a map is a table")]
    public void Ensures_a_map_is_a_table()
    {
        var schema = Single(StringMap(FieldType.String));

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": {}}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": "foo"}""")));
    }

    [Fact(DisplayName = "accepts a map with `keys` and `values`")]
    public void Accepts_a_map_with_keys_and_values()
    {
        var schema = Single(StringMap(FieldType.String));

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": {}}""")));
    }

    [Fact(DisplayName = "validates map elements")]
    public void Validates_map_elements()
    {
        var schema = Single(StringMap(FieldType.Number));

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": {"foo": 2}}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": {"foo": "foo"}}""")));
        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": {"bar": 3, "foo": 2}}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": {"bar": 3, "foo": "foo"}}""")));
    }

    [Fact(DisplayName = "ensures a record is a table")]
    public void Ensures_a_record_is_a_table()
    {
        var schema = Single(new FieldDefinition
        {
            Name = "f",
            Type = FieldType.Record,
            Fields = [new FieldDefinition { Name = "r", Type = FieldType.String }],
        });

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": {}}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": "foo"}""")));
    }

    [Fact(DisplayName = "accepts a record with empty `fields`")]
    public void Accepts_a_record_with_empty_fields()
    {
        var schema = Single(new FieldDefinition { Name = "f", Type = FieldType.Record, Fields = [] });

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": {}}""")));
    }

    [Fact(DisplayName = "validates record elements")]
    public void Validates_record_elements()
    {
        var schema = Single(StringNumberRecord("f"));

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": {"a": "foo"}}""")));
        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": {"b": 42}}""")));
        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": {"a": "foo", "b": 42}}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": {"a": 2}}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": {"b": "foo"}}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": {"a": 2, "b": "foo"}}""")));
    }

    [Fact(DisplayName = "validates nested records")]
    public void Validates_nested_records()
    {
        var schema = Single(new FieldDefinition { Name = "f", Type = FieldType.Record, Fields = [StringNumberRecord("r")] });

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": {"r": {"a": "foo"}}}""")));
        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": {"r": {"b": 42}}}""")));
        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": {"r": {"a": "foo", "b": 42}}}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": {"r": {"a": 2}}}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": {"r": {"b": "foo"}}}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": {"r": {"a": 2, "b": "foo"}}}""")));
    }

    [Fact(DisplayName = "validates shorthands type check with nested records")]
    public void Validates_shorthands_type_check_with_nested_records()
    {
        var schema = Single(StringNumberRecord("r") with
        {
            ShorthandFields =
            [
                new ShorthandField
                {
                    Field = new FieldDefinition { Name = "username", Type = FieldType.String },
                    Expand = static value => new JsonObject { ["b"] = value?.DeepClone() },
                },
            ],
        });

        var result = schema.ProcessAutoFields(TestJson.Object("""{"r": {"username": 123}}"""), ProcessContext.Insert);

        Assert.Null(result.Data);
        ErrorAssert.Equal("""{"username": "expected a string"}""", result.Errors);
    }

    private static void AssertNumberElements(FieldType type)
    {
        var schema = Single(new FieldDefinition { Name = "f", Type = type, Elements = new FieldDefinition { Type = FieldType.Number } });

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": []}""")));
        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": [1]}""")));
        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"f": [1, -1]}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": ["hello"]}""")));
        ErrorAssert.Invalid(schema.Validate(TestJson.Object("""{"f": [1, 2, "foo"]}""")));
    }

    private static FieldDefinition StringMap(FieldType valueType) => new()
    {
        Name = "f",
        Type = FieldType.Map,
        Keys = new FieldDefinition { Type = FieldType.String },
        Values = new FieldDefinition { Type = valueType },
    };

    private static FieldDefinition StringNumberRecord(string name) => new()
    {
        Name = name,
        Type = FieldType.Record,
        Fields =
        [
            new FieldDefinition { Name = "a", Type = FieldType.String },
            new FieldDefinition { Name = "b", Type = FieldType.Number },
        ],
    };

    private static EntitySchema Single(FieldDefinition field) => EntitySchema.Create(new SchemaDefinition { Fields = [field] });
}
