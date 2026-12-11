namespace WoodRun.Schema.Tests.ValidateUpdate;

public sealed partial class ValidateUpdateTests
{
    [Fact(DisplayName = "does not demand required fields")]
    public void Does_not_demand_required_fields()
    {
        var schema = EntitySchema.Create(new SchemaDefinition
        {
            Fields = [new FieldDefinition { Name = "f", Type = FieldType.Number, Required = true }],
        });

        ErrorAssert.Valid(schema.ValidateUpdate(TestJson.Object("""{"f": 123}""")));
        ErrorAssert.Valid(schema.ValidateUpdate(TestJson.Object("{}")));
    }

    [Fact(DisplayName = "demands interdependent fields")]
    public void Demands_interdependent_fields()
    {
        var schema = OnlyOneOfSchema();

        ErrorAssert.Invalid(schema.ValidateUpdate(TestJson.Object("""{"a": 12}""")));
        ErrorAssert.Invalid(schema.ValidateUpdate(TestJson.Object("""{"a": null, "b": null}""")));
        ErrorAssert.Valid(schema.ValidateUpdate(TestJson.Object("""{"a": 12, "b": null}""")));
    }

    [Fact(DisplayName = "test conditional checks")]
    public void Test_conditional_checks()
    {
        var schema = ConditionalSchema();

        var result = schema.ValidateUpdate(TestJson.Object("""{"policy": "redis"}"""));
        ErrorAssert.Invalid(result);
        Assert.NotNull(result.Errors);
        ErrorAssert.Invalid(schema.ValidateUpdate(TestJson.Object("""{"policy": "redis", "redis_host": null, "redis_port": null}""")));
        ErrorAssert.Valid(schema.ValidateUpdate(TestJson.Object("""{"policy": "redis", "redis_host": "example.com", "redis_port": 80}""")));
        ErrorAssert.Valid(schema.ValidateUpdate(TestJson.Object("""{"policy": "bla"}""")));
        ErrorAssert.Invalid(schema.ValidateUpdate(TestJson.Object("""{"policy": "redis"}""")));
        ErrorAssert.Invalid(schema.ValidateUpdate(TestJson.Object("""{"policy": "cluster"}""")));
    }

    [Fact(DisplayName = "test mutually required checks")]
    public void Test_mutually_required_checks()
    {
        var schema = EntitySchema.Create(new SchemaDefinition
        {
            Fields = StringFields("a1", "a2", "a3"),
            EntityChecks = [new MutuallyRequiredCheck(["a2"]), new MutuallyRequiredCheck(["a1", "a3"])],
        });

        var result = schema.ValidateUpdate(TestJson.Object("""{"a1": "foo"}"""));
        ErrorAssert.Invalid(result);
        Assert.Equal("all or none of these fields must be set: 'a1', 'a3'", result.Errors!.EntityErrors[0]);

        ValidWithoutErrors(schema.ValidateUpdate(TestJson.Object("""{"a2": "foo"}""")));
    }

    [Fact(DisplayName = "test mutually exclusive checks")]
    public void Test_mutually_exclusive_checks()
    {
        var schema = EntitySchema.Create(new SchemaDefinition
        {
            Fields = StringFields("a1", "a2", "a3"),
            EntityChecks = [new MutuallyExclusiveCheck(["a2"]), new MutuallyExclusiveCheck(["a1", "a3"])],
        });

        var result = schema.ValidateUpdate(TestJson.Object("""{"a1": "foo", "a3": "foo"}"""));
        ErrorAssert.Invalid(result);
        Assert.Equal("only one or none of these fields must be set: 'a1', 'a3'", result.Errors!.EntityErrors[0]);

        ValidWithoutErrors(schema.ValidateUpdate(TestJson.Object("""{"a2": "foo"}""")));
        ValidWithoutErrors(schema.ValidateUpdate(TestJson.Object("""{"a1": "foo", "a2": "foo"}""")));
        ValidWithoutErrors(schema.ValidateUpdate(TestJson.Object("{}")));
    }

    [Fact(DisplayName = "test mutually exclusive checks")]
    public void Test_mutually_exclusive_checks_with_sets()
    {
        var schema = EntitySchema.Create(new SchemaDefinition
        {
            Fields = StringFields("a1", "a2", "a3", "a4", "a5"),
            EntityChecks =
            [
                new MutuallyExclusiveSetsCheck(["a3"], ["a5"]),
                new MutuallyExclusiveSetsCheck(["a1", "a2"], ["a4", "a5"]),
            ],
        });

        var result = schema.ValidateUpdate(TestJson.Object("""{"a1": "foo", "a5": "bla"}"""));
        ErrorAssert.Invalid(result);
        Assert.Equal("these sets are mutually exclusive: ('a1'), ('a5')", result.Errors!.EntityErrors[0]);

        ValidWithoutErrors(schema.ValidateUpdate(TestJson.Object("""{"a1": "foo"}""")));

        result = schema.ValidateUpdate(TestJson.Object("""{"a3": "foo", "a5": "bla"}"""));
        ErrorAssert.Invalid(result);
        Assert.Equal("these sets are mutually exclusive: ('a3'), ('a5')", result.Errors!.EntityErrors[0]);

        ValidWithoutErrors(schema.ValidateUpdate(TestJson.Object("""{"a5": "foo"}""")));
    }

    [Fact(DisplayName = "test conditional checks on set elements")]
    public void Test_conditional_checks_on_set_elements()
    {
        var schema = SetConditionalSchema();

        var result = schema.ValidateUpdate(TestJson.Object("""{"a_set": ["foo"], "redis_host": "host_foo"}"""));
        ErrorAssert.Valid(result);
        Assert.Null(result.Errors);

        result = schema.ValidateUpdate(TestJson.Object("""{"a_set": ["foo"], "redis_host": "host_bar"}"""));
        ErrorAssert.Invalid(result);
        Assert.Equal("value must be host_foo", result.Errors!.GetMessage("redis_host"));

        result = schema.ValidateUpdate(TestJson.Object("""{"a_set": ["bar"], "redis_host": "any_other_host"}"""));
        ErrorAssert.Valid(result);
        Assert.Null(result.Errors);

        result = schema.ValidateUpdate(TestJson.Object("""{"a_set": ["forbidden"], "redis_host": "host_foo"}"""));
        ErrorAssert.Invalid(result);
        Assert.Equal("must not be one of: forbidden, also_forbidden", result.Errors!.GetTree("a_set")!.GetMessage(1));
    }

    [Fact(DisplayName = "supports entity checks on nested fields")]
    public void Supports_entity_checks_on_nested_fields()
    {
        var schema = NestedConditionalSchema();

        var result = schema.ValidateUpdate(TestJson.Object("""{"config": {"policy": "redis"}}"""));
        ErrorAssert.Invalid(result);
        Assert.NotNull(result.Errors);
        ErrorAssert.Invalid(schema.ValidateUpdate(TestJson.Object("""{"config": {"policy": "redis", "redis_host": null, "redis_port": null}}""")));
        ErrorAssert.Valid(schema.ValidateUpdate(TestJson.Object("""{"config": {"policy": "redis", "redis_host": "example.com", "redis_port": 80}}""")));
        ErrorAssert.Invalid(schema.ValidateUpdate(TestJson.Object("""{"config": {"policy": "redis"}}""")));
        ErrorAssert.Valid(schema.ValidateUpdate(TestJson.Object("""{"config": {"policy": "bla"}}""")));
    }

    [Fact(DisplayName = "does not demand interdependent fields that aren't being updated")]
    public void Does_not_demand_interdependent_fields_that_arent_being_updated() =>
        ErrorAssert.Valid(OnlyOneOfSchema().ValidateUpdate(TestJson.Object("""{"c": 15}""")));

    private static void ValidWithoutErrors(ValidationResult result)
    {
        ErrorAssert.Valid(result);
        Assert.Null(result.Errors);
    }

    private static FieldDefinition[] StringFields(params string[] names) =>
        [.. names.Select(static name => new FieldDefinition { Name = name, Type = FieldType.String })];

    private static EntitySchema OnlyOneOfSchema() =>
        EntitySchema.Create(new SchemaDefinition
        {
            Fields =
            [
                new FieldDefinition { Name = "a", Type = FieldType.Number },
                new FieldDefinition { Name = "b", Type = FieldType.Number },
                new FieldDefinition { Name = "c", Type = FieldType.Number },
                new FieldDefinition { Name = "d", Type = FieldType.Number },
            ],
            EntityChecks = [new OnlyOneOfCheck(["a", "b"])],
        });

    private static EntitySchema ConditionalSchema() =>
        EntitySchema.Create(new SchemaDefinition
        {
            Fields =
            [
                new FieldDefinition { Name = "policy", Type = FieldType.String, OneOf = ["redis", "bla"], NotOneOf = ["cluster"] },
                new FieldDefinition { Name = "redis_host", Type = FieldType.String },
                new FieldDefinition { Name = "redis_port", Type = FieldType.Number },
            ],
            EntityChecks =
            [
                RequiredWhen("policy", new FieldDefinition { Match = new LuaPattern("^redis$", Redis()) }, "redis_host"),
                RequiredWhen("policy", new FieldDefinition { Match = new LuaPattern("^redis$", Redis()) }, "redis_port"),
            ],
        });

    private static EntitySchema NestedConditionalSchema() =>
        EntitySchema.Create(new SchemaDefinition
        {
            Fields =
            [
                new FieldDefinition
                {
                    Name = "config",
                    Type = FieldType.Record,
                    Fields =
                    [
                        new FieldDefinition { Name = "policy", Type = FieldType.String, OneOf = ["redis", "bla"] },
                        new FieldDefinition { Name = "redis_host", Type = FieldType.String },
                        new FieldDefinition { Name = "redis_port", Type = FieldType.Number },
                    ],
                },
            ],
            EntityChecks =
            [
                RequiredWhen("config.policy", new FieldDefinition { Eq = "redis" }, "config.redis_host"),
                RequiredWhen("config.policy", new FieldDefinition { Eq = "redis" }, "config.redis_port"),
            ],
        });

    private static EntitySchema SetConditionalSchema() =>
        EntitySchema.Create(new SchemaDefinition
        {
            Fields =
            [
                new FieldDefinition { Name = "redis_host", Type = FieldType.String },
                new FieldDefinition
                {
                    Name = "a_set",
                    Type = FieldType.Set,
                    Elements = new FieldDefinition
                    {
                        Type = FieldType.String,
                        OneOf = ["foo", "bar"],
                        NotOneOf = ["forbidden", "also_forbidden"],
                    },
                },
            ],
            EntityChecks =
            [
                new ConditionalCheck
                {
                    IfField = "a_set",
                    IfMatch = new FieldDefinition { Elements = new FieldDefinition { Type = FieldType.String, OneOf = ["foo"] } },
                    ThenField = "redis_host",
                    ThenMatch = new FieldDefinition { Eq = "host_foo" },
                },
            ],
        });

    private static ConditionalCheck RequiredWhen(string ifField, FieldDefinition ifMatch, string thenField) =>
        new()
        {
            IfField = ifField,
            IfMatch = ifMatch,
            ThenField = thenField,
            ThenMatch = new FieldDefinition { Required = true },
        };

    [GeneratedRegex(@"^redis\z")]
    private static partial Regex Redis();
}
