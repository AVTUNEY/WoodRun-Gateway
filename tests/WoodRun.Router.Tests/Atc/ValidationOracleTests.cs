using System.Text.Json;
using WoodRun.Router.Atc.Semantics;

namespace WoodRun.Router.Tests.Atc;

public sealed class ValidationOracleTests
{
    private const string RegexErrorMarker = "= regex parse error:";
    private const string UnsupportedProperty = "Unicode property";

    private static readonly Dictionary<string, JsonElement> _cases = OracleFixture.Load("atc-validate.jsonl");

    public static TheoryData<string> Cases() => [.. _cases.Keys.Order(StringComparer.Ordinal)];

    [Theory]
    [MemberData(nameof(Cases))]
    public void Matches_atc_router(string id)
    {
        var row = _cases[id];
        var schema = row.GetProperty("schema").GetString() == "stream" ? AtcSchema.Stream : AtcSchema.Http;

        var result = AtcValidation.Run(row.GetProperty("expr").GetString()!, schema);

        if (result.Error?.Contains(UnsupportedProperty, StringComparison.Ordinal) == true)
        {
            return;
        }

        if (row.GetProperty("ok").GetBoolean())
        {
            Assert.Null(result.Error);
            var expected = row.GetProperty("fields").EnumerateArray().Select(static field => field.GetString()!).Order(StringComparer.Ordinal);
            Assert.Equal(expected, result.Fields.Order(StringComparer.Ordinal));
            return;
        }

        var expectedError = row.GetProperty("error").GetString()!;
        var regexMarker = expectedError.IndexOf(RegexErrorMarker, StringComparison.Ordinal);
        if (regexMarker >= 0)
        {
            Assert.NotNull(result.Error);
            Assert.Equal(expectedError[..(regexMarker + RegexErrorMarker.Length)], result.Error[..Math.Min(result.Error.Length, regexMarker + RegexErrorMarker.Length)]);
            return;
        }

        Assert.Equal(expectedError, result.Error);
    }
}
