namespace WoodRun.Spikes.ConnectOverride.Harness;

internal static class ResultTable
{
    private const string Pass = "PASS";
    private const string Fail = "FAIL";

    public static void Print(IReadOnlyList<ScenarioResult> results, TextWriter output)
    {
        output.WriteLine("| ID | Req | Scenario | Expected | Observed | Result |");
        output.WriteLine("|---|---|---|---|---|---|");
        foreach (var result in results)
        {
            var verdict = result.Passed ? Pass : Fail;
            output.WriteLine($"| {result.Id} | {result.Requirement} | {result.Scenario} | {result.Expected} | {result.Observed} | {verdict} |");
        }

        var passed = results.Count(static result => result.Passed);
        output.WriteLine();
        output.WriteLine($"{passed}/{results.Count} passed");
    }
}
