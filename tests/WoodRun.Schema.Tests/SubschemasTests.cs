namespace WoodRun.Schema.Tests;

public sealed class SubschemasTests
{
    [Fact(DisplayName = "validates loading a subschema")]
    public void Validates_loading_a_subschema()
    {
        var schema = EntitySchema.Create(new SchemaDefinition
        {
            Name = "test",
            SubschemaKey = "name",
            Fields = [NameField(), AbstractRecord("config")],
        });
        Assert.Null(schema.NewSubschema("my_subschema", ConfigSubschema()));

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""
            {"name": "my_subschema", "config": {"foo": "hello", "bar": 123}}
            """)));
    }

    [Fact(DisplayName = "fails if subschema doesn't exist")]
    public void Fails_if_subschema_doesnt_exist()
    {
        var schema = EntitySchema.Create(new SchemaDefinition
        {
            Name = "test",
            SubschemaKey = "name",
            Fields = [NameField()],
        });

        var result = schema.Validate(TestJson.Object("""{"name": "my_invalid_subschema"}"""));

        ErrorAssert.Equal("""{"name": "unknown type: my_invalid_subschema"}""", result);
    }

    [Fact(DisplayName = "fails if subschema doesn't exist")]
    public void Fails_if_subschema_doesnt_exist_2()
    {
        var schema = EntitySchema.Create(new SchemaDefinition
        {
            Name = "test",
            SubschemaKey = "protocols",
            Fields =
            [
                new FieldDefinition
                {
                    Name = "protocols",
                    Type = FieldType.Array,
                    Elements = new FieldDefinition { Type = FieldType.String, OneOf = ["p1", "p2"] },
                },
            ],
        });

        var first = schema.Validate(TestJson.Object("""{"protocols": ["p1"]}"""));
        ErrorAssert.Equal("""{"protocols": "unknown type: p1"}""", first);

        var second = schema.Validate(TestJson.Object("""{"protocols": ["p2"]}"""));
        ErrorAssert.Equal("""{"protocols": "unknown type: p2"}""", second);
    }

    [Fact(DisplayName = "ignores missing non-required abstract fields")]
    public void Ignores_missing_non_required_abstract_fields()
    {
        var schema = SchemaWithAbstractBla();
        Assert.Null(schema.NewSubschema("my_subschema", ConfigSubschema()));

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""
            {"name": "my_subschema", "config": {"foo": "hello", "bar": 123}}
            """)));
    }

    [Fact(DisplayName = "cannot introduce new top-level fields")]
    public void Cannot_introduce_new_top_level_fields()
    {
        var schema = EntitySchema.Create(new SchemaDefinition
        {
            Name = "test",
            SubschemaKey = "name",
            Fields = [NameField(), Record("config", [Field("foo", FieldType.Integer)])],
        });

        var error = schema.NewSubschema("my_subschema", new SchemaDefinition
        {
            Fields =
            [
                Record("config", [Field("foo", FieldType.Integer), Field("bar", FieldType.Integer)]),
                new FieldDefinition { Name = "new_field", Type = FieldType.String, Required = true },
            ],
        });

        Assert.NotNull(error);
        Assert.Equal("error in definition of 'my_subschema': new_field: cannot create a new field", error);
    }

    [Fact(DisplayName = "fails when trying to use an abstract field (incomplete subschema)")]
    public void Fails_when_trying_to_use_an_abstract_field_incomplete_subschema()
    {
        var schema = SchemaWithAbstractBla();
        Assert.Null(schema.NewSubschema("my_subschema", ConfigSubschema()));

        var result = schema.Validate(TestJson.Object("""
            {"name": "my_subschema", "config": {"foo": "hello", "bar": 123}, "bla": 456}
            """));

        ErrorAssert.Equal("""
            {"bla": "error in schema definition: abstract field was not specialized"}
            """, result);
    }

    [Fact(DisplayName = "validates using both schema and subschema")]
    public void Validates_using_both_schema_and_subschema()
    {
        var schema = EntitySchema.Create(new SchemaDefinition
        {
            Name = "test",
            SubschemaKey = "name",
            Fields = [NameField(), Field("bla", FieldType.Integer), AbstractRecord("config")],
        });
        Assert.Null(schema.NewSubschema("my_subschema", ConfigSubschema()));

        var result = schema.Validate(TestJson.Object("""
            {"name": "my_subschema", "bla": 4.5, "config": {"foo": 456, "bar": 123}}
            """));

        ErrorAssert.Equal("""
            {"bla": "expected an integer", "config": {"foo": "expected a string"}}
            """, result);
    }

    [Fact(DisplayName = "can specialize a field of the parent schema")]
    public void Can_specialize_a_field_of_the_parent_schema()
    {
        var schema = SchemaWithStringConsumer();
        Assert.Null(schema.NewSubschema("length_5", new SchemaDefinition
        {
            Fields = [new FieldDefinition { Name = "consumer", Type = FieldType.String, LenEq = 5 }],
        }));
        Assert.Null(schema.NewSubschema("no_restrictions", new SchemaDefinition { Fields = [] }));

        var result = schema.Validate(TestJson.Object("""{"name": "length_5", "consumer": "aaa"}"""));
        ErrorAssert.Equal("""{"consumer": "length must be 5"}""", result);

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"name": "length_5", "consumer": "aaaaa"}""")));
        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"name": "no_restrictions", "consumer": "aaa"}""")));
    }

    [Fact(DisplayName = "cannot change type when specializing a field")]
    public void Cannot_change_type_when_specializing_a_field()
    {
        var schema = SchemaWithStringConsumer();

        var error = schema.NewSubschema("length_5", new SchemaDefinition
        {
            Fields = [Field("consumer", FieldType.Integer)],
        });

        Assert.NotNull(error);
        Assert.Equal("error in definition of 'length_5': consumer: cannot change type in a specialized field", error);
    }

    [Fact(DisplayName = "a specialized field can force a value using 'eq'")]
    public void A_specialized_field_can_force_a_value_using_eq()
    {
        var schema = SchemaWithForeignConsumer();
        Assert.Null(schema.NewSubschema("no_consumer", new SchemaDefinition
        {
            Fields =
            [
                new FieldDefinition { Name = "consumer", Type = FieldType.Foreign, Reference = "mock_consumers", Eq = Literal.Null },
            ],
        }));
        Assert.Null(schema.NewSubschema("no_restrictions", new SchemaDefinition { Fields = [] }));

        var result = schema.Validate(TestJson.Object("""{"name": "no_consumer", "consumer": {"id": "hello"}}"""));
        ErrorAssert.Equal("""{"consumer": "value must be null"}""", result);

        ErrorAssert.Valid(schema.Validate(TestJson.Object("""{"name": "no_consumer", "consumer": null}""")));
        ErrorAssert.Valid(schema.Validate(TestJson.Object("""
            {"name": "no_restrictions", "consumer": {"id": "hello"}}
            """)));
    }

    private static EntitySchema SchemaWithForeignConsumer()
    {
        var registry = new SchemaRegistry();
        EntitySchema.Create(new SchemaDefinition
        {
            Name = "mock_consumers",
            PrimaryKey = ["id"],
            Fields = [Field("id", FieldType.String)],
        }, registry);

        return EntitySchema.Create(new SchemaDefinition
        {
            Name = "test",
            SubschemaKey = "name",
            Fields =
            [
                NameField(),
                new FieldDefinition { Name = "consumer", Type = FieldType.Foreign, Reference = "mock_consumers" },
            ],
        }, registry);
    }

    private static EntitySchema SchemaWithAbstractBla() =>
        EntitySchema.Create(new SchemaDefinition
        {
            Name = "test",
            SubschemaKey = "name",
            Fields =
            [
                NameField(),
                AbstractRecord("config"),
                new FieldDefinition { Name = "bla", Type = FieldType.Integer, Abstract = true },
            ],
        });

    private static EntitySchema SchemaWithStringConsumer() =>
        EntitySchema.Create(new SchemaDefinition
        {
            Name = "test",
            SubschemaKey = "name",
            Fields = [NameField(), Field("consumer", FieldType.String)],
        });

    private static SchemaDefinition ConfigSubschema() =>
        new() { Fields = [Record("config", [Field("foo", FieldType.String), Field("bar", FieldType.Integer)])] };

    private static FieldDefinition NameField() =>
        new() { Name = "name", Type = FieldType.String, Required = true };

    private static FieldDefinition AbstractRecord(string name) =>
        new() { Name = name, Type = FieldType.Record, Abstract = true };

    private static FieldDefinition Record(string name, IReadOnlyList<FieldDefinition> fields) =>
        new() { Name = name, Type = FieldType.Record, Fields = fields };

    private static FieldDefinition Field(string name, FieldType type) => new() { Name = name, Type = type };
}
