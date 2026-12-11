namespace WoodRun.Core.Entities;

public sealed record ActiveUnhealthy
{
    public double? Interval { get; init; }

    public IReadOnlyList<int>? HttpStatuses { get; init; }

    public int? TcpFailures { get; init; }

    public int? Timeouts { get; init; }

    public int? HttpFailures { get; init; }
}
