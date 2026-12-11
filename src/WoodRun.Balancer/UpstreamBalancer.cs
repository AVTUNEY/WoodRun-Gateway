using WoodRun.Balancer.Algorithms;
using WoodRun.Balancer.Health;
using WoodRun.Core.Entities;

namespace WoodRun.Balancer;

public sealed class UpstreamBalancer(Upstream upstream, IReadOnlyList<BalancerTarget> targets, TimeProvider time, HealthStore health)
{
    private readonly Lock _resolveLock = new();
    private Task? _resolved;
    private BalancerState _state = BalancerState.Unresolved;

    public Upstream Upstream { get; } = upstream;

    public IReadOnlyList<BalancerTarget> Targets { get; } = targets;

    public IReadOnlyList<BalancerAddress> Addresses => Volatile.Read(ref _state).Addresses;

    public DateTimeOffset Expires => Volatile.Read(ref _state).Expires;

    public HealthRules PassiveRules { get; } = HealthRules.Passive(upstream.Healthchecks.Passive);

    public HealthRules ActiveRules { get; } = HealthRules.Active(upstream.Healthchecks.Active);

    public bool HasHealthChecks => HasActiveChecks
        || Upstream.Healthchecks.Passive.Unhealthy is { } unhealthy && ((unhealthy.HttpFailures ?? 0) > 0 || (unhealthy.TcpFailures ?? 0) > 0 || (unhealthy.Timeouts ?? 0) > 0)
        || (Upstream.Healthchecks.Passive.Healthy?.Successes ?? 0) > 0;

    public bool HasActiveChecks => (Upstream.Healthchecks.Active.Healthy.Interval ?? 0) > 0 || (Upstream.Healthchecks.Active.Unhealthy.Interval ?? 0) > 0;

    public Task ProbeAsync(CancellationToken cancellationToken) => new ActiveHealthProber(this, time).RunAsync(cancellationToken);

    public void ReportHttpStatus(PeerHandle handle, int status) => Report(handle, address => PassiveReports.HttpStatus(address.Health, PassiveRules, status));

    public void ReportTcpFailure(PeerHandle handle) => Report(handle, address => PassiveReports.TcpFailure(address.Health, PassiveRules));

    public void ReportTimeout(PeerHandle handle) => Report(handle, address => PassiveReports.Timeout(address.Health, PassiveRules));

    public Task EnsureResolvedAsync(ITargetResolver resolver, CancellationToken cancellationToken)
    {
        var resolved = Volatile.Read(ref _resolved);
        if (resolved is { IsCompletedSuccessfully: true })
        {
            return resolved;
        }

        lock (_resolveLock)
        {
            if (_resolved is null || _resolved.IsFaulted || _resolved.IsCanceled)
            {
                _resolved = RefreshAsync(resolver, cancellationToken);
            }

            return _resolved;
        }
    }

    public async Task<bool> RefreshAsync(ITargetResolver resolver, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(resolver);
        var resolvedTargets = new List<BalancerTarget>(Targets.Count);
        var expires = DateTimeOffset.MaxValue;
        foreach (var target in Targets)
        {
            var resolution = await resolver.ResolveTargetAsync(target, cancellationToken);
            resolvedTargets.Add(target.WithAddresses(resolution.Addresses));
            expires = resolution.Expires < expires ? resolution.Expires : expires;
        }

        var addresses = resolvedTargets.SelectMany(static target => target.Addresses).ToArray();
        foreach (var address in addresses)
        {
            address.AttachHealth(health.For(Upstream.Id, address));
        }

        var candidate = new BalancerState(resolvedTargets, addresses, null, expires);
        var current = Volatile.Read(ref _state);
        if (current.Algorithm is not null && current.Signature == candidate.Signature)
        {
            Volatile.Write(ref _state, current with { Expires = expires });
            return false;
        }

        Volatile.Write(ref _state, candidate with { Algorithm = CreateAlgorithm(candidate) });
        return true;
    }

    public bool IsHealthy() => IsHealthy(Volatile.Read(ref _state));

    public PeerResult GetPeer(PeerHandle handle, string hashValue)
    {
        var state = Volatile.Read(ref _state);
        return IsHealthy(state) && state.Algorithm is { } algorithm
            ? algorithm.GetPeer(handle, hashValue)
            : PeerResult.Failed(BalancerErrors.BalancerUnhealthy);
    }

    public void Release(PeerHandle handle) => Volatile.Read(ref _state).Algorithm?.Release(handle);

    public void AfterBalance(PeerHandle handle, TimeSpan roundTrip) => Volatile.Read(ref _state).Algorithm?.AfterBalance(handle, roundTrip);

    private bool IsHealthy(BalancerState state)
    {
        var total = 0L;
        var unavailable = 0L;
        foreach (var address in state.Addresses)
        {
            total += address.Weight;
            unavailable += address.Available ? 0 : address.Weight;
        }

        var threshold = Upstream.Healthchecks.Threshold ?? 0;
        return total != 0 && (double)(total - unavailable) / total * 100 > threshold;
    }

    private static void Report(PeerHandle handle, Action<BalancerAddress> report)
    {
        if (handle.Address is { } address)
        {
            report(address);
        }
    }

    private IBalancingAlgorithm CreateAlgorithm(BalancerState state) => Upstream.Algorithm switch
    {
        LoadBalancingAlgorithm.ConsistentHashing => new ConsistentHashingAlgorithm(state.Targets, Upstream.Slots),
        LoadBalancingAlgorithm.LeastConnections => new LeastConnectionsAlgorithm(state.Addresses),
        LoadBalancingAlgorithm.Latency => new LatencyAlgorithm(state.Addresses, time),
        _ => new RoundRobinAlgorithm(state.Addresses),
    };
}
