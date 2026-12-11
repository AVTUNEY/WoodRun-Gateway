namespace WoodRun.Plugins.Traffic.ResponseRatelimiting;

internal sealed record ResponseRatelimitingPeriods
{
    public double? Second { get; init; }

    public double? Minute { get; init; }

    public double? Hour { get; init; }

    public double? Day { get; init; }

    public double? Month { get; init; }

    public double? Year { get; init; }

    public IEnumerable<(string Period, double Limit)> Configured()
    {
        (string Period, double? Limit)[] all = [("second", Second), ("minute", Minute), ("hour", Hour), ("day", Day), ("month", Month), ("year", Year)];
        return all.Where(static pair => pair.Limit is not null).Select(static pair => (pair.Period, pair.Limit!.Value));
    }
}
