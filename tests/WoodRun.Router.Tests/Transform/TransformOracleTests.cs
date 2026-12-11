using System.Globalization;
using System.Text.Json;
using WoodRun.Core;
using WoodRun.Router.Transform;

namespace WoodRun.Router.Tests.Transform;

public sealed class TransformOracleTests
{
    private static readonly List<JsonElement> _rows = [.. File.ReadLines(Path.Combine(AppContext.BaseDirectory, "Transform", "Fixtures", "route-transform.jsonl"))
        .Select(static line => JsonDocument.Parse(line).RootElement)];

    public static TheoryData<int> Rows() => [.. Enumerable.Range(0, _rows.Count)];

    [Theory]
    [MemberData(nameof(Rows))]
    public void Matches_the_reference_transform(int index)
    {
        var row = _rows[index];
        var route = RouteJson.Parse(row.GetProperty("route"));
        var compat = row.GetProperty("compat");

        AssertExpression(compat[0].GetString()!, TraditionalExpression.Build(route));
        if (compat[1].GetString() is { } priority && !priority.StartsWith("error", StringComparison.Ordinal))
        {
            Assert.Equal(ulong.Parse(priority, CultureInfo.InvariantCulture), RoutePriority.Of(route));
        }

        if (row.TryGetProperty("amended", out var amended))
        {
            AssertExpression(amended.GetString()!, RouteExpressions.Amended(route));
        }

        if (row.TryGetProperty("expressions", out var expressions))
        {
            AssertExpression(expressions[0].GetString()!, RouteExpressions.ForFlavor(route, RouterFlavor.Expressions));
            Assert.Equal(ulong.Parse(expressions[1].GetString()!, CultureInfo.InvariantCulture), RoutePriority.Of(route));
        }

        if (row.TryGetProperty("split", out var split))
        {
            AssertSplit(split, PathGroups.Split(route));
        }
    }

    private static void AssertSplit(JsonElement expected, IReadOnlyList<RouteMatchFields> actual)
    {
        Assert.Equal(expected.GetArrayLength(), actual.Count);
        for (var index = 0; index < actual.Count; index++)
        {
            Assert.Equal(expected[index][0].GetString(), actual[index].Id);
            Assert.Equal(expected[index][1].EnumerateArray().Select(static path => path.GetString()), actual[index].Paths!);
            Assert.Equal(ulong.Parse(expected[index][2].GetString()!, CultureInfo.InvariantCulture), RoutePriority.Of(actual[index]));
        }
    }

    private static void AssertExpression(string expected, string actual) =>
        Assert.Equal(Conjuncts.Sorted(expected), Conjuncts.Sorted(actual));
}
