using WoodRun.Core.Lua;

namespace WoodRun.Plugins.Observability.Statsd;

internal static class StatsdScope
{
    private const string UnmatchedScope = "global.unmatched";
    private const string ServiceScope = "service.";
    private const string UnnamedService = "unnamed";
    private const string ServiceTag = "service";
    private const string RouteTag = "route";
    private const string WorkspaceTag = "workspace";
    private const string ConsumerTag = "consumer";
    private const string NodeTag = "node";
    private const string StatusTag = "status";

    public static string Name(MetricsLogEntry entry, string serviceIdentifier)
    {
        if (entry.Service is null)
        {
            return UnmatchedScope;
        }

        var name = StatsdIdentifiers.Service(serviceIdentifier, entry.Service);
        return ServiceScope + (name is null ? UnnamedService : name.Replace('.', '_'));
    }

    public static IReadOnlyList<KeyValuePair<string, string>>? Tags(StatsdConfig config, StatsdMetricConfig metric, MetricsLogEntry entry, string hostname)
    {
        var workspace = StatsdIdentifiers.Workspace(metric.WorkspaceIdentifier ?? config.WorkspaceIdentifierDefault, entry.WorkspaceId);
        var service = StatsdIdentifiers.Service(metric.ServiceIdentifier ?? config.ServiceIdentifierDefault, entry.Service);
        var consumer = ConsumerIdentifiers.Resolve(metric.ConsumerIdentifier ?? config.ConsumerIdentifierDefault, entry.Consumer);
        if (service is null)
        {
            return null;
        }

        var tags = new List<KeyValuePair<string, string>> { new(ServiceTag, service) };
        if (entry.Route is { } route && (route.Name ?? route.Id) is { } routeName)
        {
            tags.Add(new(RouteTag, routeName));
        }

        tags.Add(new(WorkspaceTag, workspace));
        if (consumer is not null)
        {
            tags.Add(new(ConsumerTag, consumer));
        }

        tags.Add(new(NodeTag, hostname));
        if (entry.HasResponse && entry.Status is { } status)
        {
            tags.Add(new(StatusTag, LuaNumberText.Format(status)));
        }

        return tags;
    }
}
