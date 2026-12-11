namespace WoodRun.Schema.Tests.Shorthands;

public sealed partial class ReverseMappingFunctionTests
{
    private const string RemovalVersion = "4.0";

    [Fact(DisplayName = "notifes of error if values mismatch with replaced field")]
    public void Notifes_of_error_if_values_mismatch_with_replaced_field()
    {
        var input = TestJson.Object("""
            {
              "old_A": "not-test-1", "new_A": "TEST1",
              "old_B": "not-test-2", "new_B": { "x": "TEST2" },
              "old_C": [1, 2, 4], "new_C": [3, 2, 1]
            }
            """);

        var result = CreateSchema().ProcessAutoFields(input, ProcessContext.Insert);

        Assert.NotNull(result.Errors);
        Assert.Equal(
            "both deprecated and new field are used but their values mismatch: old_A = not-test-1 vs new_A = test1",
            result.Errors.GetMessage("old_A"));
        Assert.Equal(
            "both deprecated and new field are used but their values mismatch: old_B = not-test-2 vs new_B.x = test2",
            result.Errors.GetMessage("old_B"));
        Assert.Matches(OldCMismatch(), result.Errors.GetMessage("old_C"));
        Assert.Null(result.Data);
    }

    [Fact(DisplayName = "accepts config if both new field and deprecated field defined and their values match")]
    public void Accepts_config_if_both_new_field_and_deprecated_field_defined_and_their_values_match()
    {
        const string expected = """{ "new_A": "TEST-1", "new_B": { "x": "TEST-2" }, "new_C": [3, 2, 1] }""";

        AssertAccepted(
            """{ "old_A": "test-1", "new_A": "TEST-1", "old_B": "test-2", "new_B": { "x": "TEST-2" }, "old_C": [1, 2, 3], "new_C": [3, 2, 1] }""",
            expected);

        AssertAccepted(
            """{ "old_A": "test-1", "new_A": null, "old_B": "test-2", "new_B": { "x": null }, "old_C": [1, 2, 3], "new_C": null }""",
            expected);

        AssertAccepted(
            """{ "old_A": null, "new_A": "TEST-1", "old_B": null, "new_B": { "x": "TEST-2" }, "old_C": null, "new_C": [3, 2, 1] }""",
            expected);
    }

    [Fact(DisplayName = "allows to set explicit nulls when only one set of fields was passed")]
    public void Allows_to_set_explicit_nulls_when_only_one_set_of_fields_was_passed()
    {
        const string allNull = """{ "new_A": null, "new_B": { "x": null }, "new_C": null }""";

        AssertAccepted(allNull, allNull);

        AssertAccepted("""{ "old_A": null, "old_B": null, "old_C": null }""", allNull);
    }

    [GeneratedRegex("both deprecated and new field are used but their values mismatch: old_C = .+ vs new_C = .+")]
    private static partial Regex OldCMismatch();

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
                new FieldDefinition { Name = "new_C", Type = FieldType.Array, Elements = new FieldDefinition { Type = FieldType.Number } },
            ],
            ShorthandFields = [OldA(), OldB(), OldC()],
        });

    private static ShorthandField OldA() => new()
    {
        Field = new FieldDefinition
        {
            Name = "old_A",
            Type = FieldType.String,
            Deprecation = new Deprecation
            {
                ReplacedWith = [new ReplacedWith(["new_A"], static data => LowerNewA(data))],
                Message = "old_A is deprecated, please use new_A instead",
                RemovalInVersion = RemovalVersion,
            },
        },
        Expand = static value => new JsonObject { ["new_A"] = Upper(value) },
    };

    private static ShorthandField OldB() => new()
    {
        Field = new FieldDefinition
        {
            Name = "old_B",
            Type = FieldType.String,
            Deprecation = new Deprecation
            {
                ReplacedWith = [new ReplacedWith(["new_B", "x"], static data => LowerNewBx(data))],
                Message = "old_B is deprecated, please use new_B.x instead",
                RemovalInVersion = RemovalVersion,
            },
        },
        Expand = static value => new JsonObject { ["new_B"] = new JsonObject { ["x"] = Upper(value) } },
    };

    private static ShorthandField OldC() => new()
    {
        Field = new FieldDefinition
        {
            Name = "old_C",
            Type = FieldType.Array,
            Elements = new FieldDefinition { Type = FieldType.Number },
            Deprecation = new Deprecation
            {
                ReplacedWith = [new ReplacedWith(["new_C"], static data => SortedNewC(data))],
            },
        },
        Expand = static value => new JsonObject { ["new_C"] = value is JsonArray array ? SortNumbers(array, descending: true) : null },
    };

    private static JsonValue? Upper(JsonNode? value) =>
        value is null ? null : JsonValue.Create(value.GetValue<string>().ToUpperInvariant());

    private static FieldValue LowerNewA(JsonObject data)
    {
        if (!data.TryGetPropertyValue("new_A", out var newA))
        {
            return FieldValue.Absent;
        }

        return newA is null ? FieldValue.Null : FieldValue.Of(JsonValue.Create(newA.GetValue<string>().ToLowerInvariant()));
    }

    private static FieldValue LowerNewBx(JsonObject data) =>
        data["new_B"] is JsonObject newB && newB["x"] is JsonValue x
            ? FieldValue.Of(JsonValue.Create(x.GetValue<string>().ToLowerInvariant()))
            : FieldValue.Null;

    private static FieldValue SortedNewC(JsonObject data) =>
        data["new_C"] is JsonArray newC ? FieldValue.Of(SortNumbers(newC, descending: false)) : FieldValue.Null;

    private static JsonArray SortNumbers(JsonArray array, bool descending)
    {
        var sorted = descending
            ? array.OrderByDescending(static node => node!.GetValue<double>())
            : array.OrderBy(static node => node!.GetValue<double>());
        return [.. sorted.Select(static node => node?.DeepClone())];
    }
}
