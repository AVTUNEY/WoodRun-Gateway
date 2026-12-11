using System.Runtime.CompilerServices;

namespace WoodRun.Balancer.Dns;

internal sealed class DnsPicker
{
    private readonly ConditionalWeakTable<IReadOnlyList<DnsRecord>, StrongBox<int>> _cursors = [];

    public DnsRecord RoundRobin(IReadOnlyList<DnsRecord> records)
    {
        var cursor = _cursors.GetValue(records, static _ => new StrongBox<int>(-1));
        var next = (int)((uint)Interlocked.Increment(ref cursor.Value) % (uint)records.Count);
        return records[next];
    }

    public static DnsRecord WeightedSrv(IReadOnlyList<DnsRecord> records)
    {
        var top = records.Min(static record => record.Priority);
        var candidates = records.Where(record => record.Priority == top).ToList();
        var total = candidates.Sum(static record => Weight(record));
        var pick = Random.Shared.Next(total);
        foreach (var candidate in candidates)
        {
            pick -= Weight(candidate);
            if (pick < 0)
            {
                return candidate;
            }
        }

        return candidates[^1];
    }

    private static int Weight(DnsRecord record) => record.Weight == 0 ? 1 : record.Weight;
}
