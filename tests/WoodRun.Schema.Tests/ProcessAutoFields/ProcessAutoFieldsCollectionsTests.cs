namespace WoodRun.Schema.Tests.ProcessAutoFields;

public sealed class ProcessAutoFieldsCollectionsTests
{
    private static readonly (string Input, string Expected)[] _duplicateCases =
    [
        ("[]", "[]"),
        ("""["foo"]""", """["foo"]"""),
        ("""["foo", "bar"]""", """["foo", "bar"]"""),
        ("""["bar", "foo"]""", """["bar", "foo"]"""),
        ("""["foo", "foo", "bar"]""", """["foo", "bar"]"""),
        ("""["foo", "bar", "foo"]""", """["foo", "bar"]"""),
        ("""["foo", "foo", "foo"]""", """["foo"]"""),
        ("""["bar", "foo", "foo"]""", """["bar", "foo"]"""),
    ];

    [Fact(DisplayName = "removes duplicates preserving order")]
    public void Removes_duplicates_preserving_order()
    {
        var schema = CreateSchema(StringCollection("f", FieldType.Set));

        foreach (var (input, expected) in _duplicateCases)
        {
            var result = schema.ProcessAutoFields(TestJson.Object($$"""{"f": {{input}}}"""), ProcessContext.Insert);
            TestJson.Equal($$"""{"f": {{expected}}}""", result.Data);
        }
    }

    [Fact(DisplayName = "adds cjson.array_mt on non-empty array fields")]
    public void Adds_cjson_array_mt_on_non_empty_array_fields()
    {
        var schema = CreateSchema(StringCollection("arr", FieldType.Array));

        var data = Process(schema, """{"arr": ["hello"]}""", ProcessContext.Insert);

        Assert.IsType<JsonArray>(data["arr"]);
    }

    [Fact(DisplayName = "adds cjson.array_mt on empty array and set fields")]
    public void Adds_cjson_array_mt_on_empty_array_and_set_fields()
    {
        var schema = CreateSchema(StringCollection("arr", FieldType.Array), StringCollection("set", FieldType.Set));

        var data = Process(schema, """{"arr": [], "set": []}""", ProcessContext.Insert);

        Assert.IsType<JsonArray>(data["arr"]);
        Assert.IsType<JsonArray>(data["set"]);
    }

    [Theory]
    [InlineData(ProcessContext.Insert)]
    [InlineData(ProcessContext.Update)]
    [InlineData(ProcessContext.Select)]
    public void Adds_cjson_array_mt_on_empty_array_and_set_fields_in_every_context(ProcessContext context)
    {
        var schema = CreateSchema(StringCollection("arr", FieldType.Array), StringCollection("set", FieldType.Set));

        var data = Process(schema, """{"arr": [], "set": []}""", context);

        Assert.IsType<JsonArray>(data["arr"]);
        Assert.IsType<JsonArray>(data["set"]);
    }

    [Theory]
    [InlineData(ProcessContext.Insert)]
    [InlineData(ProcessContext.Update)]
    [InlineData(ProcessContext.Select)]
    public void Adds_a_helper_metatable_to_sets(ProcessContext context)
    {
        var schema = CreateSchema(StringCollection("set", FieldType.Set));

        var data = Process(schema, """{"set": ["http", "https"]}""", context);

        Assert.IsType<JsonArray>(data["set"]);
        TestJson.Equal("""["http", "https"]""", data["set"]);
    }

    [Theory]
    [InlineData(ProcessContext.Insert)]
    [InlineData(ProcessContext.Update)]
    [InlineData(ProcessContext.Select)]
    public void Does_not_add_a_helper_metatable_to_maps(ProcessContext context)
    {
        var schema = CreateSchema(new FieldDefinition
        {
            Name = "map",
            Type = FieldType.Map,
            Keys = new() { Type = FieldType.String },
            Values = new() { Type = FieldType.Boolean },
        });

        var data = Process(schema, """{"map": {"http": true}}""", context);

        var map = Assert.IsType<JsonObject>(data["map"]);
        Assert.True(map["http"]!.GetValue<bool>());
        Assert.False(map.ContainsKey("https"));
    }

    [Theory]
    [InlineData(ProcessContext.Insert)]
    [InlineData(ProcessContext.Update)]
    [InlineData(ProcessContext.Select)]
    public void Does_add_array_mt_metatable_to_arrays(ProcessContext context)
    {
        var schema = CreateSchema(StringCollection("arr", FieldType.Array));

        var data = Process(schema, """{"arr": ["http", "https"]}""", context);

        var array = Assert.IsType<JsonArray>(data["arr"]);
        Assert.Equal("http", array[0]!.GetValue<string>());
    }

    private static JsonObject Process(EntitySchema schema, string inputJson, ProcessContext context)
    {
        var data = schema.ProcessAutoFields(TestJson.Object(inputJson), context).Data;
        Assert.NotNull(data);
        return data;
    }

    private static FieldDefinition StringCollection(string name, FieldType type) =>
        new() { Name = name, Type = type, Elements = new() { Type = FieldType.String } };

    private static EntitySchema CreateSchema(params FieldDefinition[] fields) =>
        EntitySchema.Create(new SchemaDefinition { Fields = fields });
}
