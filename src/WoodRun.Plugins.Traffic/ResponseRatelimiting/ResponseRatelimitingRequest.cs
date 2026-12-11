namespace WoodRun.Plugins.Traffic.ResponseRatelimiting;

internal sealed class ResponseRatelimitingRequest(string identifier, long nowMilliseconds, double[][] remaining)
{
    public string Identifier { get; } = identifier;

    public long NowMilliseconds { get; } = nowMilliseconds;

    public double[][] Remaining { get; } = remaining;

    public double?[]? Increments { get; set; }

    public bool StopLog { get; set; }
}
