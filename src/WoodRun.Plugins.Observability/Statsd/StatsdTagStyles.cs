namespace WoodRun.Plugins.Observability.Statsd;

internal static class StatsdTagStyles
{
    public const string Dogstatsd = "dogstatsd";
    public const string Influxdb = "influxdb";
    public const string Librato = "librato";
    public const string Signalfx = "signalfx";

    public static IReadOnlyList<string> All { get; } = [Dogstatsd, Influxdb, Librato, Signalfx];
}
