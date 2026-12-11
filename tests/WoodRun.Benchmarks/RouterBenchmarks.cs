using System.Globalization;
using BenchmarkDotNet.Attributes;
using WoodRun.Core;
using WoodRun.Core.Entities;
using WoodRun.Router.Snapshot;

namespace WoodRun.Benchmarks;

[MemoryDiagnoser]
public class RouterBenchmarks
{
    private const int RouteCount = 100;

    private RouterSnapshot _router = null!;
    private RouteRequest _cached = null!;
    private RouteRequest[] _uncached = [];
    private int _next;

    [GlobalSetup]
    public void Setup()
    {
        var service = new Service { Id = "s", Protocol = Protocol.Http, Host = "upstream.test", Port = 80, Enabled = true };
        var bindings = Enumerable.Range(0, RouteCount).Select(index => new RouteBinding(Route(index), service));
        _router = RouterSnapshot.Build(bindings, RouterFlavor.TraditionalCompatible, cacheSize: 1_000_000);
        _cached = new RouteRequest { Uri = "/service-50/items/1", Host = "api.test" };
        _uncached = [.. Enumerable.Range(0, 100_000).Select(index => new RouteRequest { Uri = string.Create(CultureInfo.InvariantCulture, $"/service-{index % RouteCount}/items/{index}"), Host = "api.test" })];
    }

    [Benchmark]
    public RouteMatch? CachedMatch() => _router.Execute(_cached);

    [Benchmark]
    public RouteMatch? UncachedMatch() => _router.Execute(_uncached[_next++ % _uncached.Length]);

    private static Route Route(int index) => new()
    {
        Id = string.Create(CultureInfo.InvariantCulture, $"00000000-0000-4000-8000-{index:D12}"),
        Protocols = [Protocol.Http, Protocol.Https],
        HttpsRedirectStatusCode = 426,
        StripPath = true,
        PreserveHost = false,
        RequestBuffering = true,
        ResponseBuffering = true,
        Paths = [string.Create(CultureInfo.InvariantCulture, $"/service-{index}")],
        Hosts = index % 2 == 0 ? ["api.test"] : null,
    };
}
