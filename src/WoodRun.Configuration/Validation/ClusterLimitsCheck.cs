namespace WoodRun.Configuration.Validation;

internal sealed class ClusterLimitsCheck : IConfigurationCheck
{
    private const double MinimumPurgeDelay = 60;
    private const double MinimumPayload = 4194304;

    private static readonly string[] _keepaliveProperties =
        ["upstream_keepalive_pool_size", "upstream_keepalive_max_requests", "upstream_keepalive_idle_timeout"];

    public void Check(ValidationContext context)
    {
        if (context.Values.GetNumber("cluster_data_plane_purge_delay") < MinimumPurgeDelay)
        {
            context.AddError("cluster_data_plane_purge_delay must be 60 or greater");
        }

        if (context.Values.GetNumber("cluster_max_payload") < MinimumPayload)
        {
            context.AddError("cluster_max_payload must be 4194304 (4MB) or greater");
        }

        foreach (var property in _keepaliveProperties)
        {
            if (context.Values.GetNumber(property) < 0)
            {
                context.AddError(property + " must be 0 or greater");
            }
        }
    }
}
