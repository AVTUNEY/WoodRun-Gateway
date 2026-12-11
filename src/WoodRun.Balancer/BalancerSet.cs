using System.Collections.Frozen;
using WoodRun.Balancer.Health;
using WoodRun.Core.Snapshots;

namespace WoodRun.Balancer;

public sealed class BalancerSet : IAsyncDisposable
{
    private const int DefaultWeight = 100;

    private readonly FrozenDictionary<string, UpstreamBalancer> _byName;
    private readonly CancellationTokenSource _stopping = new();
    private Task _probes = Task.CompletedTask;

    private static readonly TimeSpan _refreshCheckInterval = TimeSpan.FromSeconds(1);

    private readonly TimeProvider _time;

    private BalancerSet(FrozenDictionary<string, UpstreamBalancer> byName, TimeProvider time)
    {
        _byName = byName;
        _time = time;
    }

    public static BalancerSet Build(ConfigSnapshot config, TimeProvider time, HealthStore health)
    {
        ArgumentNullException.ThrowIfNull(config);
        var targetsByUpstream = config.Targets.Items
            .OrderBy(static target => target.CreatedAt ?? 0)
            .ThenBy(static target => target.Id, StringComparer.Ordinal)
            .GroupBy(static target => target.Upstream.Id, StringComparer.Ordinal)
            .ToDictionary(static group => group.Key, static group => group.ToList(), StringComparer.Ordinal);
        var balancers = config.Upstreams.Items.Select(upstream =>
        {
            var targets = targetsByUpstream.GetValueOrDefault(upstream.Id) ?? [];
            var parsed = targets.Select(static target => BalancerTarget.Parse(target.Address, target.Weight ?? DefaultWeight)).OfType<BalancerTarget>().ToList();
            return new UpstreamBalancer(upstream, parsed, time, health);
        });
        return new BalancerSet(balancers.ToFrozenDictionary(static balancer => balancer.Upstream.Name, StringComparer.Ordinal), time);
    }

    public UpstreamBalancer? Find(string name) => _byName.GetValueOrDefault(name);

    public IEnumerable<UpstreamBalancer> All => _byName.Values;

    public void Start(ITargetResolver resolver)
    {
        ArgumentNullException.ThrowIfNull(resolver);
        _probes = Task.WhenAll(_byName.Values.Select(balancer => StartAsync(balancer, resolver, _time, _stopping.Token)));
    }

    public async ValueTask DisposeAsync()
    {
        await _stopping.CancelAsync();
        await _probes.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        _stopping.Dispose();
    }

    private static async Task StartAsync(UpstreamBalancer balancer, ITargetResolver resolver, TimeProvider time, CancellationToken cancellationToken)
    {
        await balancer.EnsureResolvedAsync(resolver, cancellationToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        var probing = balancer.HasActiveChecks ? balancer.ProbeAsync(cancellationToken) : Task.CompletedTask;
        await Task.WhenAll(probing, RefreshLoopAsync(balancer, resolver, time, cancellationToken));
    }

    private static async Task RefreshLoopAsync(UpstreamBalancer balancer, ITargetResolver resolver, TimeProvider time, CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(_refreshCheckInterval, time);
        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                if (time.GetUtcNow() >= balancer.Expires)
                {
                    await balancer.RefreshAsync(resolver, cancellationToken);
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }
}
