namespace WoodRun.Schema.Tests.ValidateUpdate;

public sealed class ValidateUpdateTransformationCombinationTests
{
    private const string AllFields = "all or none of these fields must be set: 'i1', 'i2', 'n1', 'n2'";
    private const string InputFields = "all or none of these fields must be set: 'i1', 'i2'";
    private const string Empty = "{}";
    private const string Full = """{"i1": "foo", "i2": "bar", "n1": "foo", "n2": "bar"}""";
    private const string I1 = """{"i1": "foo"}""";
    private const string I2 = """{"i2": "bar"}""";
    private const string N1 = """{"n1": "foo"}""";
    private const string N2 = """{"n2": "bar"}""";
    private const string N1N2 = """{"n1": "foo", "n2": "bar"}""";
    private const string I1I2 = """{"i1": "foo", "i2": "bar"}""";
    private const string I1N1 = """{"i1": "foo", "n1": "foo"}""";
    private const string I1N2 = """{"i1": "foo", "n2": "bar"}""";
    private const string I1N1N2 = """{"i1": "foo", "n1": "foo", "n2": "bar"}""";
    private const string I2N1 = """{"i2": "bar", "n1": "foo"}""";
    private const string I2N2 = """{"i2": "bar", "n2": "bar"}""";
    private const string I2N1N2 = """{"i2": "bar", "n1": "foo", "n2": "bar"}""";
    private const string I1I2N1 = """{"i1": "foo", "i2": "bar", "n1": "foo"}""";
    private const string I1I2N2 = """{"i1": "foo", "i2": "bar", "n2": "bar"}""";

    public static TheoryData<string, string, string, string, string?, string?> Cases()
    {
        var data = new TheoryData<string, string, string, string, string?, string?>();
        foreach (var kind in new[] { SchemaKinds.Schema, SchemaKinds.Subschema })
        {
            foreach (var (id, input, original, readBeforeWrite, expected) in AllCases())
            {
                data.Add(kind, id, input, original, readBeforeWrite, expected);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Test_mutually_required_checks_specified_by_transformations_with_needs_combinations(
        string kind, string caseId, string input, string original, string? readBeforeWrite, string? expected)
    {
        var schema = CreateSchema(kind);

        var result = schema.ValidateUpdate(
            TestJson.Object(input),
            TestJson.Object(original),
            readBeforeWrite is null ? null : TestJson.Object(readBeforeWrite));

        if (expected is null)
        {
            Assert.True(result.IsValid, caseId + ": " + result.Errors?.ToJson().ToJsonString());
            Assert.Null(result.Errors);
            return;
        }

        Assert.False(result.IsValid, caseId);
        Assert.Equal(expected, result.Errors!.EntityErrors[0]);
    }

    private static EntitySchema CreateSchema(string kind) =>
        SchemaKinds.Create(kind, new SchemaDefinition
        {
            Fields =
            [
                new FieldDefinition { Name = "i1", Type = FieldType.String },
                new FieldDefinition { Name = "i2", Type = FieldType.String },
                new FieldDefinition { Name = "n1", Type = FieldType.String },
                new FieldDefinition { Name = "n2", Type = FieldType.String },
            ],
            Transformations =
            [
                new Transformation
                {
                    Input = ["i1", "i2"],
                    Needs = ["n1", "n2"],
                    OnWrite = static _ => TransformResult.Ok([]),
                },
            ],
        });

    private static IEnumerable<(string, string, string, string?, string?)> AllCases() =>
        [.. CompleteInputCases(), .. MissingSecondInputCases(), .. MissingFirstInputCases(), .. NeedsOnlyCases()];

    private static (string, string, string, string?, string?)[] CompleteInputCases() =>
    [
        ("01", Empty, Empty, null, null),
        ("02", Empty, Full, null, null),
        ("03", Full, I1I2N1, null, null),
        ("04", Full, I1I2N2, null, null),
        ("05", Full, I1I2, null, null),
        ("06", I1I2N1, I1I2, null, AllFields),
        ("07", I1I2N2, I1I2, null, AllFields),
        ("08", I1I2N2, I1I2, null, AllFields),
    ];

    private static (string, string, string, string?, string?)[] MissingSecondInputCases() =>
    [
        ("09", I1N1N2, I1N1N2, null, AllFields),
        ("10", I1N1, I1N1, null, AllFields),
        ("11", I1N1N2, I1N1, null, AllFields),
        ("12", Full, I1N1, null, InputFields),
        ("13", I1N2, I1N2, null, AllFields),
        ("14", I1N1N2, I1N2, null, AllFields),
        ("15", Full, I1N2, null, InputFields),
        ("16", I1, I1, null, AllFields),
        ("17", I1N1, I1, null, AllFields),
        ("18", I1N1N2, I1, null, AllFields),
        ("19", Full, I1, null, InputFields),
    ];

    private static (string, string, string, string?, string?)[] MissingFirstInputCases() =>
    [
        ("20", I2N1N2, I2N1N2, null, AllFields),
        ("21", I2N1, I2N1, null, AllFields),
        ("22", I2N2, I2N2, null, AllFields),
        ("23", I2, I2, null, AllFields),
    ];

    private static (string, string, string, string?, string?)[] NeedsOnlyCases() =>
    [
        ("24", N1N2, N1N2, """{"n1": "old-foo", "n2": "old-bar"}""", AllFields),
        ("25", N1, N1, """{"n1": "old-foo"}""", AllFields),
        ("26", N2, N2, """{"n2": "old-bar"}""", AllFields),
        ("27", N1N2, N1N2, N1N2, null),
        ("28", N1, N1, N1, null),
        ("29", N2, N2, N2, null),
    ];
}
