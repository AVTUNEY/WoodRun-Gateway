namespace WoodRun.Plugins.Observability.Statsd;

internal sealed class StatsdCustomMetrics(StatsdConfig config)
{
    private const string One = "1";
    private const string MissingRoute = "attempt to index local 'route' (a nil value)";

    private static readonly string _counter = StatTypes.Suffix(StatTypes.Counter);
    private static readonly string _set = StatTypes.Suffix(StatTypes.Set);

    public static bool Handles(string name) => name is StatsdMetricNames.UniqueUsers or StatsdMetricNames.RequestPerUser
        or StatsdMetricNames.StatusCount or StatsdMetricNames.StatusCountPerUser or StatsdMetricNames.StatusCountPerWorkspace
        or StatsdMetricNames.StatusCountPerUserPerRoute or StatsdMetricNames.ShdictUsage;

    public string? Write(string? scope, MetricsLogEntry entry, StatsdMetricConfig metric, StatsdLogger logger)
    {
        if (config.TagStyle is not null)
        {
            return null;
        }

        var consumer = ConsumerIdentifiers.Resolve(metric.ConsumerIdentifier ?? config.ConsumerIdentifierDefault, entry.Consumer);
        var status = LuaValueText.Format(entry.Status);
        var rate = metric.SampleRate;
        switch (metric.Name)
        {
            case StatsdMetricNames.UniqueUsers when consumer is not null:
                logger.Send($"{scope}.user.uniques", consumer, _set, null);
                break;
            case StatsdMetricNames.RequestPerUser when consumer is not null:
                logger.Send($"{scope}.user.{consumer}.request.count", One, _counter, rate);
                break;
            case StatsdMetricNames.StatusCount:
                logger.Send($"{scope}.status.{status}", One, _counter, rate);
                break;
            case StatsdMetricNames.StatusCountPerUser when consumer is not null:
                logger.Send($"{scope}.user.{consumer}.status.{status}", One, _counter, rate);
                break;
            case StatsdMetricNames.StatusCountPerWorkspace:
                var workspace = StatsdIdentifiers.Workspace(metric.WorkspaceIdentifier ?? config.WorkspaceIdentifierDefault, entry.WorkspaceId);
                logger.Send($"{scope}.workspace.{workspace}.status.{status}", One, _counter, rate);
                break;
            case StatsdMetricNames.StatusCountPerUserPerRoute when consumer is not null:
                return PerRoute(entry, consumer, status, rate, logger);
        }

        return null;
    }

    private static string? PerRoute(MetricsLogEntry entry, string consumer, string status, double? rate, StatsdLogger logger)
    {
        if (entry.Route is not { } route)
        {
            return MissingRoute;
        }

        if (route.Id is { } routeId)
        {
            logger.Send($"route.{routeId}.user.{consumer}.status.{status}", One, _counter, rate);
        }

        return null;
    }
}
