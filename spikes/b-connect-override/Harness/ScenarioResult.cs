namespace WoodRun.Spikes.ConnectOverride.Harness;

internal sealed record ScenarioResult(string Id, string Requirement, string Scenario, string Expected, string Observed, bool Passed)
{
    public static ScenarioResult Compare(string id, string requirement, string scenario, string expected, string observed) =>
        new(id, requirement, scenario, expected, observed, string.Equals(expected, observed, StringComparison.Ordinal));
}
