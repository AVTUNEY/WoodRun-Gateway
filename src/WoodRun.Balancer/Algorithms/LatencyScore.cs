namespace WoodRun.Balancer.Algorithms;

internal sealed class LatencyScore(long createdAt)
{
    private long _ewmaBits;
    private long _touchedAt = createdAt;

    public double Current(TimeProvider time, double roundTripSeconds, double decaySeconds)
    {
        var ewma = BitConverter.Int64BitsToDouble(Interlocked.Read(ref _ewmaBits));
        var elapsed = Math.Max(0, time.GetElapsedTime(Interlocked.Read(ref _touchedAt)).TotalSeconds);
        var weight = Math.Exp(-elapsed / decaySeconds);
        return (ewma * weight) + (roundTripSeconds * (1.0 - weight));
    }

    public void Update(TimeProvider time, double roundTripSeconds, double decaySeconds)
    {
        var updated = Current(time, roundTripSeconds, decaySeconds);
        Interlocked.Exchange(ref _ewmaBits, BitConverter.DoubleToInt64Bits(updated));
        Interlocked.Exchange(ref _touchedAt, time.GetTimestamp());
    }
}
