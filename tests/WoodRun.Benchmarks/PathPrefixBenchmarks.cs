using BenchmarkDotNet.Attributes;

namespace WoodRun.Benchmarks;

[MemoryDiagnoser]
public class PathPrefixBenchmarks
{
    private static readonly string[] _prefixes =
        ["/users", "/orders", "/orders/v2", "/inventory", "/payments", "/search", "/static", "/admin"];

    private readonly string _path = "/orders/v2/12345/items?expand=true";

    [Benchmark(Baseline = true)]
    public int StringStartsWith()
    {
        var longest = -1;
        for (var index = 0; index < _prefixes.Length; index++)
        {
            if (_path.StartsWith(_prefixes[index], StringComparison.Ordinal) && _prefixes[index].Length > longest)
            {
                longest = _prefixes[index].Length;
            }
        }

        return longest;
    }

    [Benchmark]
    public int SpanStartsWith()
    {
        var path = _path.AsSpan();
        var longest = -1;
        foreach (var prefix in _prefixes)
        {
            if (path.StartsWith(prefix) && prefix.Length > longest)
            {
                longest = prefix.Length;
            }
        }

        return longest;
    }
}
