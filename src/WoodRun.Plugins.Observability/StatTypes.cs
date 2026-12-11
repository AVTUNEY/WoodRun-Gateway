namespace WoodRun.Plugins.Observability;

internal static class StatTypes
{
    public const string Counter = "counter";
    public const string Gauge = "gauge";
    public const string Set = "set";
    public const string Distribution = "distribution";

    private const string Missing = "nil";

    public static IReadOnlyList<string> Statsd { get; } = [Counter, Gauge, "histogram", "meter", Set, "timer"];

    public static IReadOnlyList<string> Datadog { get; } = [Counter, Gauge, "histogram", "meter", Set, "timer", Distribution];

    public static string Suffix(string statType) => statType switch
    {
        Gauge => "g",
        Counter => "c",
        "timer" => "ms",
        "histogram" => "h",
        "meter" => "m",
        Set => "s",
        Distribution => "d",
        _ => Missing,
    };
}
