namespace WoodRun.Schema.Tests.ProcessAutoFields;

public sealed class ProcessAutoFieldsTests
{
    private const string BadValuesJson = """
        {
          "my_array": "hello",
          "my_set": "hello",
          "my_number": "hello",
          "my_integer": "hello",
          "my_boolean": "hello",
          "my_string": 123,
          "my_record": "hello",
          "my_map": "hello",
          "my_json": 123
        }
        """;

    private static readonly string[] _allTypeFieldNames = ["a", "b", "c", "d", "e", "f", "g", "h"];

    [Theory]
    [InlineData(ProcessContext.Insert)]
    [InlineData(ProcessContext.Update)]
    [InlineData(ProcessContext.Upsert)]
    public void Returns_new_table_when_called_with_context(ProcessContext context)
    {
        var schema = DefaultStringSchema();
        var original = new JsonObject();

        var result = schema.ProcessAutoFields(original, context);

        Assert.Null(result.Errors);
        Assert.NotNull(result.Data);
        Assert.NotSame(original, result.Data);
        if (context == ProcessContext.Update)
        {
            Assert.False(result.Data.ContainsKey("f"));
        }
        else
        {
            Assert.Equal("test", result.Data["f"]!.GetValue<string>());
        }

        Assert.False(original.ContainsKey("f"));
    }

    [Fact(DisplayName = "modifies table in place when called with \"select\" context")]
    public void Modifies_table_in_place_when_called_with_select_context()
    {
        var schema = DefaultStringSchema();
        var original = new JsonObject();

        var result = schema.ProcessAutoFields(original, ProcessContext.Select);

        Assert.Null(result.Errors);
        Assert.Same(original, result.Data);
        Assert.Equal("test", result.Data!["f"]!.GetValue<string>());
        Assert.Equal("test", original["f"]!.GetValue<string>());
    }

    [Fact(DisplayName = "produces ngx.null for non-required fields")]
    public void Produces_ngx_null_for_non_required_fields()
    {
        var schema = AllTypesSchema();
        AutoFieldsHelpers.AssertAllTypesCovered(schema.Fields);

        var result = schema.ProcessAutoFields([], ProcessContext.Insert);

        Assert.Null(result.Errors);
        Assert.NotNull(result.Data);
        foreach (var name in _allTypeFieldNames.Append("j"))
        {
            AutoFieldsHelpers.AssertNullField(result.Data, name);
        }
    }

    [Fact(DisplayName = "does not produce non-required fields on 'update'")]
    public void Does_not_produce_non_required_fields_on_update()
    {
        var schema = AllTypesSchema();
        AutoFieldsHelpers.AssertAllTypesCovered(schema.Fields);

        var result = schema.ProcessAutoFields([], ProcessContext.Update);

        Assert.Null(result.Errors);
        Assert.NotNull(result.Data);
        foreach (var name in _allTypeFieldNames)
        {
            Assert.False(result.Data.ContainsKey(name), name);
        }
    }

    [Fact(DisplayName = "lets invalid values pass unchanged")]
    public void Lets_invalid_values_pass_unchanged()
    {
        var schema = InvalidValuesSchema();
        AutoFieldsHelpers.AssertAllTypesCovered(schema.Fields);
        var badValue = TestJson.Object(BadValuesJson);

        var data = schema.ProcessAutoFields(badValue, ProcessContext.Insert);
        Assert.Null(data.Errors);
        TestJson.Equal(BadValuesJson, data.Data);

        var data2 = schema.ProcessAutoFields(badValue, ProcessContext.Update);
        Assert.Null(data2.Errors);
        TestJson.Equal(BadValuesJson, data2.Data);
    }

    [Fact(DisplayName = "correctly flags check_immutable_fields when immutable present in schema")]
    public void Correctly_flags_check_immutable_fields_when_immutable_present_in_schema()
    {
        var schema = NameSchema(immutable: true);

        var result = schema.ProcessAutoFields(TestJson.Object("""{"name": "bob"}"""), ProcessContext.Update);

        Assert.True(result.CheckImmutableFields);
    }

    [Fact(DisplayName = "correctly flags check_immutable_fields when immutable absent from schema")]
    public void Correctly_flags_check_immutable_fields_when_immutable_absent_from_schema()
    {
        var schema = NameSchema(immutable: false);

        var result = schema.ProcessAutoFields(TestJson.Object("""{"name": "bob"}"""), ProcessContext.Update);

        Assert.False(result.CheckImmutableFields);
    }

    private static EntitySchema DefaultStringSchema() => EntitySchema.Create(new SchemaDefinition
    {
        Fields = [new FieldDefinition { Name = "f", Type = FieldType.String, Default = "test" }],
    });

    private static EntitySchema NameSchema(bool immutable) => EntitySchema.Create(new SchemaDefinition
    {
        Name = "test",
        Fields = [new FieldDefinition { Name = "name", Type = FieldType.String, Immutable = immutable }],
    });

    private static EntitySchema AllTypesSchema() => EntitySchema.Create(new SchemaDefinition
    {
        Fields =
        [
            new FieldDefinition { Name = "a", Type = FieldType.Array, Elements = new() { Type = FieldType.String } },
            new FieldDefinition { Name = "b", Type = FieldType.Set, Elements = new() { Type = FieldType.String } },
            new FieldDefinition { Name = "c", Type = FieldType.Number },
            new FieldDefinition { Name = "d", Type = FieldType.Integer },
            new FieldDefinition { Name = "e", Type = FieldType.Boolean },
            new FieldDefinition { Name = "f", Type = FieldType.String },
            new FieldDefinition { Name = "g", Type = FieldType.Record, Fields = [] },
            new FieldDefinition { Name = "h", Type = FieldType.Map, Keys = new(), Values = new() },
            new FieldDefinition { Name = "j", Type = FieldType.Json, JsonSchema = AutoFieldsHelpers.StringJsonSchema },
        ],
    });

    private static EntitySchema InvalidValuesSchema() => EntitySchema.Create(new SchemaDefinition
    {
        Fields =
        [
            new FieldDefinition { Name = "my_array", Type = FieldType.Array, Elements = new() { Type = FieldType.String } },
            new FieldDefinition { Name = "my_set", Type = FieldType.Set, Elements = new() { Type = FieldType.String } },
            new FieldDefinition { Name = "my_number", Type = FieldType.Number },
            new FieldDefinition { Name = "my_integer", Type = FieldType.Integer },
            new FieldDefinition { Name = "my_boolean", Type = FieldType.Boolean },
            new FieldDefinition { Name = "my_string", Type = FieldType.String },
            new FieldDefinition
            {
                Name = "my_record",
                Type = FieldType.Record,
                Fields = [new FieldDefinition { Name = "my_field", Type = FieldType.Integer }],
            },
            new FieldDefinition { Name = "my_map", Type = FieldType.Map, Keys = new(), Values = new() },
            new FieldDefinition { Name = "my_json", Type = FieldType.Json, JsonSchema = AutoFieldsHelpers.StringJsonSchema },
        ],
    });
}
