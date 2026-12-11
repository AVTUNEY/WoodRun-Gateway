namespace WoodRun.Plugins.Observability.Statsd;

internal static class StatsdMetricNames
{
    public const string RequestPerUser = "request_per_user";
    public const string StatusCount = "status_count";
    public const string StatusCountPerUser = "status_count_per_user";
    public const string UniqueUsers = "unique_users";
    public const string StatusCountPerWorkspace = "status_count_per_workspace";
    public const string StatusCountPerUserPerRoute = "status_count_per_user_per_route";
    public const string ShdictUsage = "shdict_usage";

    public static IReadOnlyList<string> All { get; } =
    [
        LogStatistics.GatewayLatency, LogStatistics.Latency, LogStatistics.RequestCount, RequestPerUser,
        LogStatistics.RequestSize, LogStatistics.ResponseSize, StatusCount, StatusCountPerUser,
        UniqueUsers, LogStatistics.UpstreamLatency,
        StatusCountPerWorkspace, StatusCountPerUserPerRoute,
        ShdictUsage,
    ];
}
