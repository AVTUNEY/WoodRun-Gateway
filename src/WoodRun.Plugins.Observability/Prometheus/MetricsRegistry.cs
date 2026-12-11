using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Text;

namespace WoodRun.Plugins.Observability.Prometheus;

internal sealed class MetricsRegistry(string prefix)
{
    private const string Infinity = "Inf";

    private readonly ConcurrentDictionary<string, MetricFamily> _families = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, StrongBox<double>> _shared = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, double> _local = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<SeriesKey, StrongBox<double>?[]> _series = new();

    public MetricFamily Register(MetricFamily family) => _families.GetOrAdd(family.Name, family);

    public void Increment(MetricFamily family, IReadOnlyList<string> values, double amount = 1)
    {
        var key = new SeriesKey(family, values);
        Add(Cell(key, Cells(key), 0), amount);
    }

    public void Observe(MetricFamily family, IReadOnlyList<string> values, double value)
    {
        var key = new SeriesKey(family, values);
        var cells = Cells(key);
        var buckets = family.Buckets!;
        for (var index = 0; index < buckets.Count; index++)
        {
            if (value <= buckets[index])
            {
                Add(Cell(key, cells, index), 1);
            }
        }

        Add(Cell(key, cells, buckets.Count), 1);
        Add(Cell(key, cells, buckets.Count + 1), 1);
        Add(Cell(key, cells, buckets.Count + 2), value);
    }

    public void Set(MetricFamily family, IReadOnlyList<string> values, double value) =>
        _local[MetricText.Name(family.Name, family.Labels, values)] = value;

    public void Reset(MetricFamily family)
    {
        foreach (var key in _local.Keys.Where(key => MetricText.ShortName(key) == family.Name))
        {
            _local.TryRemove(key, out _);
        }
    }

    public string Render(bool localOnly)
    {
        var keys = (localOnly ? [] : _shared.Keys).Concat(_local.Keys).Order(StringComparer.Ordinal).ToList();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var output = new StringBuilder();
        foreach (var key in keys)
        {
            var isLocal = _local.TryGetValue(key, out var localValue);
            var value = isLocal ? localValue : _shared[key].Value;
            var shortName = MetricText.ShortName(key);
            if (seen.Add(shortName) && _families.TryGetValue(shortName, out var family))
            {
                output.Append("# HELP ").Append(prefix).Append(shortName).Append(' ').Append(family.Help).Append('\n');
                output.Append("# TYPE ").Append(prefix).Append(shortName).Append(' ').Append(family.Kind.ToString().ToLowerInvariant()).Append('\n');
            }

            output.Append(prefix).Append(isLocal ? key : MetricText.FixBucket(key)).Append(' ').Append(MetricText.Value(value)).Append('\n');
        }

        return output.ToString();
    }

    private StrongBox<double>?[] Cells(SeriesKey key) =>
        _series.GetOrAdd(key, static key => new StrongBox<double>?[key.Family.Buckets is { } buckets ? buckets.Count + 3 : 1]);

    private StrongBox<double> Cell(SeriesKey key, StrongBox<double>?[] cells, int index) =>
        cells[index] ??= _shared.GetOrAdd(CellName(key, index), static _ => new StrongBox<double>());

    private static string CellName(SeriesKey key, int index)
    {
        var family = key.Family;
        if (family.Buckets is not { } buckets)
        {
            return MetricText.Name(family.Name, family.Labels, key.Values);
        }

        return index < buckets.Count
            ? MetricText.Name(family.Name + "_bucket", family.Labels, key.Values, MetricText.Bucket(buckets[index], family.BucketFormat!))
            : (index - buckets.Count) switch
            {
                0 => MetricText.Name(family.Name + "_bucket", family.Labels, key.Values, Infinity),
                1 => MetricText.Name(family.Name + "_count", family.Labels, key.Values),
                _ => MetricText.Name(family.Name + "_sum", family.Labels, key.Values),
            };
    }

    private static void Add(StrongBox<double> cell, double amount)
    {
        double current;
        do
        {
            current = Volatile.Read(ref cell.Value);
        }
        while (Interlocked.CompareExchange(ref cell.Value, current + amount, current) != current);
    }
}
