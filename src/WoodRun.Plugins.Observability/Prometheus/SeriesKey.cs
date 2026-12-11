namespace WoodRun.Plugins.Observability.Prometheus;

internal readonly struct SeriesKey(MetricFamily family, IReadOnlyList<string> values) : IEquatable<SeriesKey>
{
    public MetricFamily Family { get; } = family;

    public IReadOnlyList<string> Values { get; } = values;

    public bool Equals(SeriesKey other)
    {
        if (!ReferenceEquals(Family, other.Family) || Values.Count != other.Values.Count)
        {
            return false;
        }

        for (var index = 0; index < Values.Count; index++)
        {
            if (!string.Equals(Values[index], other.Values[index], StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    public override bool Equals(object? obj) => obj is SeriesKey other && Equals(other);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(Family));
        foreach (var value in Values)
        {
            hash.Add(value, StringComparer.Ordinal);
        }

        return hash.ToHashCode();
    }
}
