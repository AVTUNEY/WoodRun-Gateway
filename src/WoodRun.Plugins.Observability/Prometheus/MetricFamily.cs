namespace WoodRun.Plugins.Observability.Prometheus;

internal sealed record MetricFamily(string Name, string Help, MetricKind Kind, IReadOnlyList<string> Labels, IReadOnlyList<double>? Buckets = null)
{
    public string? BucketFormat { get; } = Buckets is null ? null : MetricText.BucketFormat(Buckets);
}
