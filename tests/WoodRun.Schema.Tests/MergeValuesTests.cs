namespace WoodRun.Schema.Tests;

public sealed class MergeValuesTests
{
    [Fact(DisplayName = "should correctly merge records")]
    public void Should_correctly_merge_records()
    {
        var schema = EntitySchema.Create(new SchemaDefinition
        {
            Name = "test",
            Fields =
            [
                new FieldDefinition
                {
                    Name = "config",
                    Type = FieldType.Record,
                    Fields =
                    [
                        new FieldDefinition { Name = "foo", Type = FieldType.String },
                        new FieldDefinition { Name = "bar", Type = FieldType.String },
                    ],
                },
                new FieldDefinition { Name = "name", Type = FieldType.String },
            ],
        });
        var oldValues = TestJson.Object("""{ "name": "test", "config": { "foo": "dog", "bar": "cat" } }""");
        var newValues = TestJson.Object("""{ "name": "test", "config": { "foo": "pig" } }""");

        var values = schema.MergeValues(newValues, oldValues);

        Assert.Equal("pig", values["config"]!["foo"]!.GetValue<string>());
        Assert.Equal("cat", values["config"]!["bar"]!.GetValue<string>());
    }
}
