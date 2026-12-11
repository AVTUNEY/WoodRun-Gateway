namespace WoodRun.Balancer;

public interface ITargetResolver
{
    ValueTask<TargetResolution> ResolveTargetAsync(BalancerTarget target, CancellationToken cancellationToken);
}
