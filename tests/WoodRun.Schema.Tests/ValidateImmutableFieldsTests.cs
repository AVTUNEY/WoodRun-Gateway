namespace WoodRun.Schema.Tests;

public sealed class ValidateImmutableFieldsTests
{
    private const string Immutable = "immutable field cannot be updated";

    [Fact(DisplayName = "returns ok when immutable unset in schema fields")]
    public void Returns_ok_when_immutable_unset_in_schema_fields()
    {
        var schema = Create(new FieldDefinition { Name = "name", Type = FieldType.String });

        var result = schema.ValidateImmutableFields(TestJson.Object("""{ "name": "test1" }"""), TestJson.Object("""{ "name": "test2" }"""));

        ErrorAssert.Valid(result);
    }

    [Fact(DisplayName = "returns errors when immutable set incoming field being updated")]
    public void Returns_errors_when_immutable_set_incoming_field_being_updated()
    {
        var schema = Create(
            new FieldDefinition { Name = "name", Type = FieldType.String, Immutable = true },
            new FieldDefinition { Name = "address", Type = FieldType.String, Immutable = true },
            new FieldDefinition { Name = "email", Type = FieldType.String });
        var input = TestJson.Object("""{ "name": "test1", "address": "a", "email": "a@thing.com" }""");
        var entity = TestJson.Object("""{ "name": "test2", "address": "b", "email": "b@thing.com" }""");

        var result = schema.ValidateImmutableFields(input, entity);

        ErrorAssert.Invalid(result);
        Assert.Equal(Immutable, result.Errors!.GetMessage("name"));
        Assert.Equal(Immutable, result.Errors.GetMessage("address"));
        Assert.False(result.Errors.ContainsKey("email"));
    }

    [Fact(DisplayName = "returns ok when immutable set incoming field being updated and value is same")]
    public void Returns_ok_when_immutable_set_incoming_field_being_updated_and_value_is_same()
    {
        var schema = Create(new FieldDefinition { Name = "name", Type = FieldType.String, Immutable = true });

        var result = schema.ValidateImmutableFields(TestJson.Object("""{ "name": "test1" }"""), TestJson.Object("""{ "name": "test1" }"""));

        ErrorAssert.Valid(result);
    }

    [Fact(DisplayName = "can assess if set type immutable fields are similar")]
    public void Can_assess_if_set_type_immutable_fields_are_similar()
    {
        var schema = Create(new FieldDefinition { Name = "table", Type = FieldType.Set, Immutable = true });
        var input = TestJson.Object("""{ "table": { "dog": "hello", "cat": { "bat": "hello" } } }""");
        var entity = TestJson.Object("""{ "table": { "dog": "hello", "cat": { "bat": "hello" } } }""");

        ErrorAssert.Valid(schema.ValidateImmutableFields(input, entity));
    }

    [Fact(DisplayName = "can assess if foriegn type immutable fields are similar")]
    public void Can_assess_if_foriegn_type_immutable_fields_are_similar()
    {
        var schema = Create(Foriegn());
        var input = TestJson.Object("""{ "entity": { "id": "1" } }""");
        var entity = TestJson.Object("""{ "entity": { "id": "1" } }""");

        ErrorAssert.Valid(schema.ValidateImmutableFields(input, entity));
    }

    [Fact(DisplayName = "can assess if array type immutable fields are similar")]
    public void Can_assess_if_array_type_immutable_fields_are_similar()
    {
        var schema = Create(new FieldDefinition { Name = "list", Type = FieldType.Array, Immutable = true });
        var input = TestJson.Object("""{ "list": ["dog", "bat", "cat"] }""");
        var entity = TestJson.Object("""{ "list": ["bat", "cat", "dog"] }""");

        ErrorAssert.Valid(schema.ValidateImmutableFields(input, entity));
    }

    [Fact(DisplayName = "can assess if set type immutable fields are not similar")]
    public void Can_assess_if_set_type_immutable_fields_are_not_similar()
    {
        var schema = Create(new FieldDefinition { Name = "table", Type = FieldType.Set, Immutable = true });
        var input = TestJson.Object("""{ "table": { "dog": "hello", "cat": { "bat": "hello" } } }""");
        var entity = TestJson.Object("""{ "table": { "dog": "hello", "cat": { "bat": "goodbye" } } }""");

        var result = schema.ValidateImmutableFields(input, entity);

        ErrorAssert.Invalid(result);
        Assert.Equal(Immutable, result.Errors!.GetMessage("table"));
    }

    [Fact(DisplayName = "can assess if foriegn type immutable fields are not similar")]
    public void Can_assess_if_foriegn_type_immutable_fields_are_not_similar()
    {
        var schema = Create(Foriegn());
        var input = TestJson.Object("""{ "entity": { "id": "1" } }""");
        var entity = TestJson.Object("""{ "entity": { "id": "2" } }""");

        var result = schema.ValidateImmutableFields(input, entity);

        ErrorAssert.Invalid(result);
        Assert.Equal(Immutable, result.Errors!.GetMessage("entity"));
    }

    [Fact(DisplayName = "can assess if array type immutable fields are not similar")]
    public void Can_assess_if_array_type_immutable_fields_are_not_similar()
    {
        var schema = Create(new FieldDefinition { Name = "list", Type = FieldType.Array, Immutable = true });
        var input = TestJson.Object("""{ "list": ["dog", "bat", "cat"] }""");
        var entity = TestJson.Object("""{ "list": ["bat", "cat", "rat"] }""");

        var result = schema.ValidateImmutableFields(input, entity);

        ErrorAssert.Invalid(result);
        Assert.Equal(Immutable, result.Errors!.GetMessage("list"));
    }

    private static FieldDefinition Foriegn() =>
        new() { Name = "entity", Type = FieldType.Unknown, UnknownTypeName = "foriegn", Immutable = true };

    private static EntitySchema Create(params FieldDefinition[] fields) =>
        EntitySchema.Create(new SchemaDefinition { Name = "test", Fields = fields });
}
