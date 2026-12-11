namespace WoodRun.Data.Postgres.Events;

public sealed record ClusterEventOptions
{
    public const double DefaultPollInterval = 5;

    public double PollInterval { get; init; } = DefaultPollInterval;

    public double PollOffset { get; init; }

    public double PollDelay { get; init; }
}
