namespace WoodRun.Schema.Tests.ProcessAutoFields;

public sealed class ProcessAutoFieldsDefaultsTests
{
    private const string NestedDefaultJson = """{"r": {"a": "nr", "b": 123}}""";

    [Fact(DisplayName = "honors given default values")]
    public void Honors_given_default_values()
    {
        var schema = EntitySchema.Create(new SchemaDefinition { Fields = DefaultValueFields() });
        AutoFieldsHelpers.AssertAllTypesCovered(schema.Fields);

        var data = schema.ProcessAutoFields([], ProcessContext.Insert).Data;

        Assert.NotNull(data);
        TestJson.Equal("""["foo", "bar"]""", data["a"]);
        TestJson.Equal("[2112, 5150]", data["b"]);
        TestJson.Equal("1984", data["c"]);
        TestJson.Equal("42", data["d"]);
        Assert.True(data["e"]!.GetValue<bool>());
        Assert.Equal("foo", data["f"]!.GetValue<string>());
        TestJson.Equal("""{"foo": 1, "bar": 2}""", data["g"]);
        TestJson.Equal("""{"f": 123}""", data["h"]);
        TestJson.Equal(NestedDefaultJson, data["nested_record"]);
    }

    [Fact(DisplayName = "detects an empty Lua table as a default for an set and marks it as a json array")]
    public void Detects_an_empty_Lua_table_as_a_default_for_an_set_and_marks_it_as_a_json_array() =>
        AssertEmptyArrayDefault("s", FieldType.Set);

    [Fact(DisplayName = "detects an empty Lua table as a default for an array and marks it as a json array")]
    public void Detects_an_empty_Lua_table_as_a_default_for_an_array_and_marks_it_as_a_json_array() =>
        AssertEmptyArrayDefault("a", FieldType.Array);

    [Fact(DisplayName = "accepts cjson.empty_array as a default for an array")]
    public void Accepts_cjson_empty_array_as_a_default_for_an_array() =>
        AssertEmptyArrayDefault("b", FieldType.Array);

    [Fact(DisplayName = "accepts a table marked with cjson.empty_array_mt as a default for an array")]
    public void Accepts_a_table_marked_with_cjson_empty_array_mt_as_a_default_for_an_array() =>
        AssertEmptyArrayDefault("c", FieldType.Array);

    [Fact(DisplayName = "accepts a table marked with cjson.array_mt as a default for an array")]
    public void Accepts_a_table_marked_with_cjson_array_mt_as_a_default_for_an_array() =>
        AssertEmptyArrayDefault("d", FieldType.Array);

    [Fact(DisplayName = "nested defaults in required records produce a default record")]
    public void Nested_defaults_in_required_records_produce_a_default_record()
    {
        var schema = RequiredNestedRecordSchema();

        var data = schema.ProcessAutoFields([], ProcessContext.Insert).Data;

        Assert.NotNull(data);
        TestJson.Equal(NestedDefaultJson, data["nested_record"]);
    }

    [Fact(DisplayName = "null in required records only produces a default record on select")]
    public void Null_in_required_records_only_produces_a_default_record_on_select()
    {
        var schema = RequiredNestedRecordSchema();

        var data = ProcessNullRecord(schema, ProcessContext.Insert);
        AutoFieldsHelpers.AssertNullField(data, "nested_record");
        ErrorAssert.Invalid(schema.Validate(data));

        data = ProcessNullRecord(schema, ProcessContext.Update);
        AutoFieldsHelpers.AssertNullField(data, "nested_record");
        ErrorAssert.Invalid(schema.ValidateUpdate(data));

        data = ProcessNullRecord(schema, ProcessContext.Upsert);
        AutoFieldsHelpers.AssertNullField(data, "nested_record");
        ErrorAssert.Invalid(schema.ValidateUpdate(data));

        data = ProcessNullRecord(schema, ProcessContext.Select);
        TestJson.Equal(NestedDefaultJson, data["nested_record"]);
        ErrorAssert.Valid(schema.Validate(data));
    }

    [Fact(DisplayName = "honors 'false' as a default")]
    public void Honors_false_as_a_default()
    {
        var schema = BooleanDefaultSchema(false);

        Assert.False(ProcessBoolean(schema, "{}"));
        Assert.False(ProcessBoolean(schema, """{"b": false}"""));
        Assert.True(ProcessBoolean(schema, """{"b": true}"""));
    }

    [Fact(DisplayName = "honors 'true' as a default")]
    public void Honors_true_as_a_default()
    {
        var schema = BooleanDefaultSchema(true);

        Assert.True(ProcessBoolean(schema, "{}"));
        Assert.False(ProcessBoolean(schema, """{"b": false}"""));
        Assert.True(ProcessBoolean(schema, """{"b": true}"""));
    }

    [Fact(DisplayName = "does not demand required fields")]
    public void Does_not_demand_required_fields()
    {
        var schema = EntitySchema.Create(new SchemaDefinition
        {
            Fields = [new FieldDefinition { Name = "f", Type = FieldType.Number, Required = true }],
        });

        Assert.NotNull(schema.ProcessAutoFields(TestJson.Object("""{"f": 123}"""), ProcessContext.Insert).Data);
        Assert.NotNull(schema.ProcessAutoFields([], ProcessContext.Insert).Data);
    }

    [Fact(DisplayName = "non-required fields do not generate defaults")]
    public void Non_required_fields_do_not_generate_defaults()
    {
        var schema = EntitySchema.Create(new SchemaDefinition
        {
            Fields = [new FieldDefinition { Name = "f", Type = FieldType.Number }],
        });

        var data = schema.ProcessAutoFields([], ProcessContext.Insert).Data;

        Assert.NotNull(data);
        AutoFieldsHelpers.AssertNullField(data, "f");
    }

    private static void AssertEmptyArrayDefault(string name, FieldType type)
    {
        var schema = EntitySchema.Create(new SchemaDefinition
        {
            Fields =
            [
                new FieldDefinition
                {
                    Name = name,
                    Type = type,
                    Elements = new() { Type = FieldType.String },
                    Default = Literal.Json("[]"),
                },
            ],
        });

        var data = schema.ProcessAutoFields([], ProcessContext.Insert).Data;

        Assert.NotNull(data);
        Assert.Equal($$"""{"{{name}}":[]}""", data.ToJsonString());
    }

    private static JsonObject ProcessNullRecord(EntitySchema schema, ProcessContext context)
    {
        var data = schema.ProcessAutoFields(TestJson.Object("""{"nested_record": null}"""), context).Data;
        Assert.NotNull(data);
        return data;
    }

    private static bool ProcessBoolean(EntitySchema schema, string inputJson)
    {
        var data = schema.ProcessAutoFields(TestJson.Object(inputJson), ProcessContext.Insert).Data;
        Assert.NotNull(data);
        return data["b"]!.GetValue<bool>();
    }

    private static EntitySchema BooleanDefaultSchema(bool defaultValue) => EntitySchema.Create(new SchemaDefinition
    {
        Fields = [new FieldDefinition { Name = "b", Type = FieldType.Boolean, Default = defaultValue }],
    });

    private static EntitySchema RequiredNestedRecordSchema() => EntitySchema.Create(new SchemaDefinition
    {
        Fields =
        [
            new FieldDefinition
            {
                Name = "nested_record",
                Type = FieldType.Record,
                Required = true,
                Fields =
                [
                    new FieldDefinition
                    {
                        Name = "r",
                        Type = FieldType.Record,
                        Required = true,
                        Fields =
                        [
                            new FieldDefinition { Name = "a", Type = FieldType.String, Default = "nr" },
                            new FieldDefinition { Name = "b", Type = FieldType.Number, Default = 123 },
                        ],
                    },
                ],
            },
        ],
    });

    private static FieldDefinition[] DefaultValueFields() =>
    [
        new FieldDefinition
        {
            Name = "a",
            Type = FieldType.Array,
            Elements = new() { Type = FieldType.String },
            Default = Literal.Json("""["foo", "bar"]"""),
        },
        new FieldDefinition
        {
            Name = "b",
            Type = FieldType.Set,
            Elements = new() { Type = FieldType.Number },
            Default = Literal.Json("[2112, 5150]"),
        },
        new FieldDefinition { Name = "c", Type = FieldType.Number, Default = 1984 },
        new FieldDefinition { Name = "d", Type = FieldType.Integer, Default = 42 },
        new FieldDefinition { Name = "e", Type = FieldType.Boolean, Default = true },
        new FieldDefinition { Name = "f", Type = FieldType.String, Default = "foo" },
        new FieldDefinition
        {
            Name = "g",
            Type = FieldType.Map,
            Keys = new() { Type = FieldType.String },
            Values = new() { Type = FieldType.Number },
            Default = Literal.Json("""{"foo": 1, "bar": 2}"""),
        },
        new FieldDefinition
        {
            Name = "h",
            Type = FieldType.Record,
            Fields = [new FieldDefinition { Name = "f", Type = FieldType.Number }],
            Default = Literal.Json("""{"f": 123}"""),
        },
        NestedRecordWithDefault(),
        new FieldDefinition { Name = "j", Type = FieldType.Json, JsonSchema = AutoFieldsHelpers.StringJsonSchema },
    ];

    private static FieldDefinition NestedRecordWithDefault() => new()
    {
        Name = "nested_record",
        Type = FieldType.Record,
        Default = Literal.Json(NestedDefaultJson),
        Fields =
        [
            new FieldDefinition
            {
                Name = "r",
                Type = FieldType.Record,
                Fields =
                [
                    new FieldDefinition { Name = "a", Type = FieldType.String },
                    new FieldDefinition { Name = "b", Type = FieldType.Number },
                ],
            },
        ],
    };
}
