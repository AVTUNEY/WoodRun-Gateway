namespace WoodRun.Balancer.Health;

public sealed class TargetHealth
{
    private const long CounterMask = 0xFFFFFFFFL;
    private const long FailureMask = 0xFFFFFF00L;
    private const long SuccessMask = 0x000000FFL;
    private const int StateShift = 32;
    private const int CounterBits = 0xFF;

    private long _packed = (long)HealthStatus.Healthy << StateShift;

    public HealthStatus Status => (HealthStatus)(Volatile.Read(ref _packed) >> StateShift);

    public bool IsAvailable => Status is HealthStatus.Healthy or HealthStatus.MostlyHealthy;

    public HealthStatus? Report(HealthStatus report, int limit, HealthCounter counter)
    {
        if (limit == 0)
        {
            return null;
        }

        while (true)
        {
            var packed = Volatile.Read(ref _packed);
            var current = (HealthStatus)(packed >> StateShift);
            if (current == report)
            {
                return null;
            }

            var counters = (packed + (long)counter) & CounterMask;
            var count = (int)((counters / (long)counter) & CounterBits);
            var masked = counters & (counter == HealthCounter.Success ? SuccessMask : FailureMask);
            var next = NextStatus(current, report, count, limit, masked);
            var updated = ((long)next << StateShift) | masked;
            if (Interlocked.CompareExchange(ref _packed, updated, packed) == packed)
            {
                return next != current ? next : null;
            }
        }
    }

    public void Force(HealthStatus status) => Volatile.Write(ref _packed, (long)status << StateShift);

    private static HealthStatus NextStatus(HealthStatus current, HealthStatus report, int count, int limit, long masked) => current switch
    {
        _ when count >= limit => report,
        HealthStatus.Healthy when (masked & FailureMask) > 0 => HealthStatus.MostlyHealthy,
        HealthStatus.Unhealthy when (masked & SuccessMask) > 0 => HealthStatus.MostlyUnhealthy,
        _ => current,
    };
}
