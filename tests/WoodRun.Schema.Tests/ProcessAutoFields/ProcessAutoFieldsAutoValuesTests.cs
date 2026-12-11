namespace WoodRun.Schema.Tests.ProcessAutoFields;

public sealed partial class ProcessAutoFieldsAutoValuesTests
{
    private const int RandomStringLength = 32;
    private const double TimestampShift = 10;

    [Fact(DisplayName = "auto-produces an UUID with 'uuid' and 'auto'")]
    public void Auto_produces_an_UUID_with_uuid_and_auto()
    {
        var schema = SingleFieldSchema(new FieldDefinition { Name = "f", Type = FieldType.String, Uuid = true, Auto = true });

        var data = Process(schema, [], ProcessContext.Insert);

        Assert.Matches(UuidPattern(), data["f"]!.GetValue<string>());
    }

    [Fact(DisplayName = "auto-produces a random with 'string' and 'auto'")]
    public void Auto_produces_a_random_with_string_and_auto()
    {
        var schema = SingleFieldSchema(new FieldDefinition { Name = "f", Type = FieldType.String, Auto = true });

        var data = Process(schema, [], ProcessContext.Insert);

        Assert.Equal(RandomStringLength, data["f"]!.GetValue<string>().Length);
    }

    [Fact(DisplayName = "auto-produces a timestamp with 'created_at' and 'auto'")]
    public void Auto_produces_a_timestamp_with_created_at_and_auto()
    {
        var schema = SingleFieldSchema(TimestampField("created_at"));

        var data = Process(schema, [], ProcessContext.Update);
        Assert.Null(data["created_at"]);

        data = Process(schema, data, ProcessContext.Insert);
        AutoFieldsHelpers.AssertNumber(data["created_at"]);
    }

    [Fact(DisplayName = "auto-updates a timestamp with 'updated_at' and 'auto'")]
    public void Auto_updates_a_timestamp_with_updated_at_and_auto()
    {
        var schema = SingleFieldSchema(TimestampField("updated_at"));

        var data = Process(schema, [], ProcessContext.Update);
        var timestamp = AutoFieldsHelpers.Number(data["updated_at"]) - TimestampShift;
        data["updated_at"] = timestamp;

        data = Process(schema, data, ProcessContext.Update);

        Assert.True(AutoFieldsHelpers.Number(data["updated_at"]) > timestamp);
    }

    [Fact(DisplayName = "does not auto-update a timestamp with 'created_at' or 'updated_at' and 'auto' upon retrival")]
    public void Does_not_auto_update_a_timestamp_with_created_at_or_updated_at_and_auto_upon_retrival()
    {
        var schema = EntitySchema.Create(new SchemaDefinition
        {
            Fields = [TimestampField("created_at"), TimestampField("updated_at")],
        });

        var data = Process(schema, [], ProcessContext.Insert);
        var createdTimestamp = AutoFieldsHelpers.Number(data["created_at"]) - TimestampShift;
        var updatedTimestamp = AutoFieldsHelpers.Number(data["updated_at"]) - TimestampShift;
        data["created_at"] = createdTimestamp;
        data["updated_at"] = updatedTimestamp;

        data = Process(schema, data, ProcessContext.Select);

        Assert.Equal(updatedTimestamp, AutoFieldsHelpers.Number(data["created_at"]));
        Assert.Equal(updatedTimestamp, AutoFieldsHelpers.Number(data["updated_at"]));
    }

    [Fact(DisplayName = "strips down the decimal part on integers when selecting, but not in other contexts")]
    public void Strips_down_the_decimal_part_on_integers_when_selecting_but_not_in_other_contexts()
    {
        var schema = SingleFieldSchema(new FieldDefinition { Name = "fingers", Type = FieldType.Integer });

        var selected = Process(schema, TestJson.Object("""{"fingers": 5.5}"""), ProcessContext.Select);
        Assert.Equal(5, AutoFieldsHelpers.Number(selected["fingers"]));

        var inserted = Process(schema, TestJson.Object("""{"fingers": 5.5}"""), ProcessContext.Insert);
        Assert.Equal(5.5, AutoFieldsHelpers.Number(inserted["fingers"]));
    }

    [GeneratedRegex(@"^[0-9A-Fa-f]{8}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{12}\z")]
    private static partial Regex UuidPattern();

    private static JsonObject Process(EntitySchema schema, JsonObject input, ProcessContext context)
    {
        var data = schema.ProcessAutoFields(input, context).Data;
        Assert.NotNull(data);
        return data;
    }

    private static FieldDefinition TimestampField(string name) =>
        new() { Name = name, Type = FieldType.Number, Timestamp = true, Auto = true };

    private static EntitySchema SingleFieldSchema(FieldDefinition field) =>
        EntitySchema.Create(new SchemaDefinition { Fields = [field] });
}
