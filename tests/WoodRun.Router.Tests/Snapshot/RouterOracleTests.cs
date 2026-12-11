using System.Text.Json;
using WoodRun.Router.Snapshot;

namespace WoodRun.Router.Tests.Snapshot;

public sealed class RouterOracleTests
{
    private static readonly List<JsonElement> _scenarios = [.. File.ReadLines(Path.Combine(AppContext.BaseDirectory, "Snapshot", "Fixtures", "router-scenarios.jsonl"))
        .Select(static line => JsonDocument.Parse(line).RootElement)];

    public static TheoryData<string> Scenarios() => [.. _scenarios.Select(static scenario => scenario.GetProperty("id").GetString()!)];

    [Theory]
    [MemberData(nameof(Scenarios))]
    public void Selects_what_the_reference_router_selects(string id)
    {
        var scenario = _scenarios.Single(item => item.GetProperty("id").GetString() == id);
        var router = RouterSnapshot.Build(scenario.GetProperty("routes").EnumerateArray().Select(ScenarioJson.Binding), ScenarioJson.Flavor(scenario));
        Assert.Empty(router.Errors);

        var failures = new List<string>();
        foreach (var request in scenario.GetProperty("requests").EnumerateArray())
        {
            var expected = request.GetProperty("expected");
            var actual = router.Execute(ScenarioJson.Request(request));
            var difference = MatchComparison.Describe(expected, actual);
            if (difference is not null)
            {
                failures.Add($"{request.GetProperty("method").GetString()} {request.GetProperty("uri").GetString()} host={request.GetProperty("host").GetString()}: {difference}");
            }
        }

        Assert.True(failures.Count == 0, string.Join("\n", failures));
    }
}
