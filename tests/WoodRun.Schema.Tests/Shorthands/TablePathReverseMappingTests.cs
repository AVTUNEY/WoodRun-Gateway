namespace WoodRun.Schema.Tests.Shorthands;

public sealed class TablePathReverseMappingTests
{
    private const string RemovalVersion = "4.0";

    [Fact(DisplayName = "notifes of error if values mismatch with replaced field")]
    public void Notifes_of_error_if_values_mismatch_with_replaced_field()
    {
        var input = TestJson.Object("""
            {
              "old_A": "not-test-1", "new_A": "test-1",
              "old_B": "not-test-2", "new_B": { "x": "test-2" },
              "old_C": "abc", "new_C": "not-abc",
              "old_D": "test-4", "new_D_1": "test-4", "new_D_2": "not-test-4"
            }
            """);

        var result = CreateSchema().ProcessAutoFields(input, ProcessContext.Insert);

        ErrorAssert.Equal("""
            {
              "old_A": "both deprecated and new field are used but their values mismatch: old_A = not-test-1 vs new_A = test-1",
              "old_B": "both deprecated and new field are used but their values mismatch: old_B = not-test-2 vs new_B.x = test-2",
              "old_C": "both deprecated and new field are used but their values mismatch: old_C = abc vs new_C = not-abc",
              "old_D": "both deprecated and new field are used but their values mismatch: old_D = test-4 vs new_D_2 = not-test-4"
            }
            """, result.Errors);
        Assert.Null(result.Data);
    }

    [Fact(DisplayName = "accepts config if both new field and deprecated field defined and their values match")]
    public void Accepts_config_if_both_new_field_and_deprecated_field_defined_and_their_values_match()
    {
        AssertAccepted(
            """{ "old_A": "test-1", "new_A": "test-1", "old_B": "test-2", "new_B": { "x": "test-2" }, "old_D": "test-4", "new_D_1": "test-4", "new_D_2": "test-4" }""",
            """{ "new_A": "test-1", "new_B": { "x": "test-2" }, "new_C": "abc", "new_D_1": "test-4", "new_D_2": "test-4" }""");

        AssertAccepted(
            """{ "old_A": "test-1", "new_A": "test-1", "old_B": "test-2", "new_B": { "x": "test-2" }, "old_C": "test-3", "new_D_1": "test-4-1", "new_D_2": "test-4-2" }""",
            """{ "new_A": "test-1", "new_B": { "x": "test-2" }, "new_C": "test-3", "new_D_1": "test-4-1", "new_D_2": "test-4-2" }""");

        AssertAccepted(
            """{ "old_A": "test-1", "new_A": null, "old_B": "test-2", "new_B": { "x": null }, "old_C": "test-3", "new_C": null, "old_D": "test-4", "new_D_1": null, "new_D_2": null }""",
            """{ "new_A": "test-1", "new_B": { "x": "test-2" }, "new_C": "test-3", "new_D_1": "test-4", "new_D_2": "test-4" }""");

        AssertAccepted(
            """{ "old_A": null, "new_A": "test-1", "old_B": null, "new_B": { "x": "test-2" }, "old_C": null, "new_C": "test-3", "old_D": null, "new_D_1": "test-4-1", "new_D_2": "test-4-2" }""",
            """{ "new_A": "test-1", "new_B": { "x": "test-2" }, "new_C": "test-3", "new_D_1": "test-4-1", "new_D_2": "test-4-2" }""");
    }

    [Fact(DisplayName = "allows to set explicit nulls when only one set of fields was passed")]
    public void Allows_to_set_explicit_nulls_when_only_one_set_of_fields_was_passed()
    {
        const string allNull = """{ "new_A": null, "new_B": { "x": null }, "new_C": null, "new_D_1": null, "new_D_2": null }""";

        AssertAccepted(allNull, allNull);

        AssertAccepted("""{ "old_A": null, "old_B": null, "old_C": null, "old_D": null }""", allNull);
    }

    private static void AssertAccepted(string inputJson, string expectedJson)
    {
        var result = CreateSchema().ProcessAutoFields(TestJson.Object(inputJson), ProcessContext.Insert);

        Assert.Null(result.Errors);
        TestJson.Equal(expectedJson, result.Data);
    }

    private static EntitySchema CreateSchema() =>
        EntitySchema.Create(new SchemaDefinition
        {
            Name = "test",
            Fields =
            [
                new FieldDefinition { Name = "new_A", Type = FieldType.String },
                new FieldDefinition
                {
                    Name = "new_B",
                    Type = FieldType.Record,
                    Fields = [new FieldDefinition { Name = "x", Type = FieldType.String }],
                },
                new FieldDefinition { Name = "new_C", Type = FieldType.String, Default = "abc", Required = true },
                new FieldDefinition { Name = "new_D_1", Type = FieldType.String },
                new FieldDefinition { Name = "new_D_2", Type = FieldType.String },
            ],
            ShorthandFields = [OldA(), OldB(), OldC(), OldD()],
        });

    private static ShorthandField OldA() => new()
    {
        Field = Deprecated("old_A", "old_A is deprecated, please use new_A instead", [new ReplacedWith(["new_A"])]),
        Expand = static value => new JsonObject { ["new_A"] = value?.DeepClone() },
    };

    private static ShorthandField OldB() => new()
    {
        Field = Deprecated("old_B", "old_B is deprecated, please use new_B.x instead", [new ReplacedWith(["new_B", "x"])]),
        Expand = static value => new JsonObject { ["new_B"] = new JsonObject { ["x"] = value?.DeepClone() } },
    };

    private static ShorthandField OldC() => new()
    {
        Field = Deprecated("old_C", "old_C is deprecated, please use new_C instead", [new ReplacedWith(["new_C"])]),
        Expand = static value => new JsonObject { ["new_C"] = value?.DeepClone() },
    };

    private static ShorthandField OldD() => new()
    {
        Field = Deprecated(
            "old_D",
            "old_D is deprecated, please use new_D_1 and new_D_2 instead",
            [new ReplacedWith(["new_D_1"]), new ReplacedWith(["new_D_2"])]),
        Expand = static value => new JsonObject { ["new_D_1"] = value?.DeepClone(), ["new_D_2"] = value?.DeepClone() },
    };

    private static FieldDefinition Deprecated(string name, string message, IReadOnlyList<ReplacedWith> replacedWith) => new()
    {
        Name = name,
        Type = FieldType.String,
        Deprecation = new Deprecation { ReplacedWith = replacedWith, Message = message, RemovalInVersion = RemovalVersion },
    };
}
