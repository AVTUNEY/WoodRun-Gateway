using WoodRun.Core.Lua;

namespace WoodRun.Plugins.Observability.Statsd;

internal sealed class StatsdMetricWriter(StatsdConfig config, string hostname)
{
    private const double SkippedValue = -1;
    private const string RequestField = "request";
    private const string ResponseField = "response";
    private const string LatenciesField = "latencies";

    private readonly StatsdCustomMetrics _custom = new(config);
    private readonly IReadOnlyList<StatsdMetricConfig> _metrics = config.Metrics ?? [];

    public string? Write(MetricsLogEntry entry, StatsdLogger logger)
    {
        if (MissingField(entry) is { } missing)
        {
            return $"attempt to index field '{missing}' (a nil value)";
        }

        foreach (var metric in _metrics)
        {
            if (WriteMetric(entry, metric, logger) is { } error)
            {
                return error;
            }
        }

        return null;
    }

    private string? WriteMetric(MetricsLogEntry entry, StatsdMetricConfig metric, StatsdLogger logger)
    {
        var tagged = config.TagStyle is not null;
        var tags = tagged ? StatsdScope.Tags(config, metric, entry, hostname) : null;
        var scope = tagged ? null : StatsdScope.Name(entry, metric.ServiceIdentifier ?? config.ServiceIdentifierDefault);
        if (StatsdCustomMetrics.Handles(metric.Name))
        {
            return _custom.Write(scope, entry, metric, logger);
        }

        if (LogStatistics.Value(metric.Name, entry) is not { } value || value == SkippedValue || LogStatistics.StatName(metric.Name) is not { } stat)
        {
            return null;
        }

        var kind = StatTypes.Suffix(metric.StatType);
        if (tagged)
        {
            logger.Send(stat, LuaNumberText.Format(value), kind, metric.SampleRate, tags, config.TagStyle);
        }
        else
        {
            logger.Send(scope + "." + stat, LuaNumberText.Format(value), kind, metric.SampleRate);
        }

        return null;
    }

    private static string? MissingField(MetricsLogEntry entry)
    {
        if (!entry.HasRequest)
        {
            return RequestField;
        }

        if (!entry.HasResponse)
        {
            return ResponseField;
        }

        return entry.HasLatencies ? null : LatenciesField;
    }
}
