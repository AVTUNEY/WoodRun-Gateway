namespace WoodRun.Schema.Tests.ProcessAutoFields;

public sealed class ProcessAutoFieldsEmptyStringsTests
{
    private const string InputJson = """
        {
          "str": "",
          "rec": {
            "str": "",
            "arr": ["", "a", ""],
            "set": ["", "a", ""],
            "map": {"key": ""},
            "est": ""
          },
          "arr": ["", "a", ""],
          "set": ["", "a", ""],
          "map": {"key": ""},
          "est": ""
        }
        """;

    [Fact(DisplayName = "produces nil for empty string fields with selects")]
    public void Produces_nil_for_empty_string_fields_with_selects()
    {
        var schema = CreateSchema();

        var result = schema.ProcessAutoFields(TestJson.Object(InputJson), ProcessContext.Select);

        Assert.Null(result.Errors);
        var data = result.Data;
        Assert.NotNull(data);
        Assert.False(data.ContainsKey("str"));
        AssertCollectionsAndEmptyString(data);

        var record = data["rec"]!.AsObject();
        Assert.False(record.ContainsKey("str"));
        AssertCollectionsAndEmptyString(record);
    }

    [Fact(DisplayName = "produces ngx.null (when asked) for empty string fields with selects")]
    public void Produces_ngx_null_when_asked_for_empty_string_fields_with_selects()
    {
        var schema = CreateSchema();

        var result = schema.ProcessAutoFields(TestJson.Object(InputJson), ProcessContext.Select, new ProcessOptions { Nulls = true });

        Assert.Null(result.Errors);
        var data = result.Data;
        Assert.NotNull(data);
        AutoFieldsHelpers.AssertNullField(data, "str");
        AssertCollectionsAndEmptyString(data);

        var record = data["rec"]!.AsObject();
        AutoFieldsHelpers.AssertNullField(record, "str");
        AssertCollectionsAndEmptyString(record);
    }

    private static void AssertCollectionsAndEmptyString(JsonObject data)
    {
        TestJson.Equal("""["", "a", ""]""", data["arr"]);
        TestJson.Equal("""["", "a"]""", data["set"]);
        TestJson.Equal("""{"key": ""}""", data["map"]);
        Assert.Equal("", data["est"]!.GetValue<string>());
    }

    private static EntitySchema CreateSchema() => EntitySchema.Create(new SchemaDefinition
    {
        Fields =
        [
            new FieldDefinition { Name = "str", Type = FieldType.String },
            new FieldDefinition { Name = "rec", Type = FieldType.Record, Fields = CollectionFields() },
            .. CollectionFields().Skip(1),
        ],
    });

    private static FieldDefinition[] CollectionFields() =>
    [
        new FieldDefinition { Name = "str", Type = FieldType.String },
        new FieldDefinition { Name = "arr", Type = FieldType.Array, Elements = new() { Type = FieldType.String } },
        new FieldDefinition { Name = "set", Type = FieldType.Set, Elements = new() { Type = FieldType.String } },
        new FieldDefinition
        {
            Name = "map",
            Type = FieldType.Map,
            Keys = new() { Type = FieldType.String },
            Values = new() { Type = FieldType.String },
        },
        new FieldDefinition { Name = "est", Type = FieldType.String, LenMin = 0 },
    ];
}
