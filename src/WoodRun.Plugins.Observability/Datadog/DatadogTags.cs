using WoodRun.Core.Lua;

namespace WoodRun.Plugins.Observability.Datadog;

internal static class DatadogTags
{
    public const string ServiceName = "name";
    public const string Status = "status";
    public const string Consumer = "consumer";

    private const string MissingStatus = "-";

    public static List<string> Compose(DatadogConfig config, MetricsLogEntry entry, string? consumerId, IReadOnlyList<string>? metricTags)
    {
        var service = entry.Service is { } entity ? (entity.Name ?? entity.Host ?? "").Replace('.', '_') : "";
        var status = entry.HasResponse && entry.Status is { } code ? LuaNumberText.Format(code) : MissingStatus;
        var tags = new List<string>
        {
            (config.ServiceNameTag ?? ServiceName) + ":" + service,
            (config.StatusTag ?? Status) + ":" + status,
        };
        if (consumerId is not null)
        {
            tags.Add((config.ConsumerTag ?? Consumer) + ":" + consumerId);
        }

        if (metricTags is not null)
        {
            tags.AddRange(metricTags);
        }

        return tags;
    }
}
