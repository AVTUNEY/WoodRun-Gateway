using System.Text.Json.Nodes;
using WoodRun.Data.Postgres.Dao;

namespace WoodRun.Data.Postgres.Events;

public static class ChangeEvents
{
    public const string InvalidationsChannel = "invalidations";
    public const string TargetsChannel = "balancer:targets";
    public const string UpstreamsChannel = "balancer:upstreams";
    public const string RouterVersion = "router:version";
    public const string PluginsIteratorVersion = "plugins_iterator:version";

    private const string IdField = "id";
    private const string NameField = "name";
    private const string UpstreamField = "upstream";

    public static IReadOnlyList<(string Channel, string Data)> For(EntityChange change, DaoRegistry daos)
    {
        ArgumentNullException.ThrowIfNull(change);
        ArgumentNullException.ThrowIfNull(daos);
        var events = new List<(string Channel, string Data)>();
        if (daos.Contains(change.Entity))
        {
            var dao = daos[change.Entity];
            var key = dao.CacheKey(change.Value);
            events.Add((InvalidationsChannel, key));
            if (change.OldValue is { } old && dao.CacheKey(old) is var oldKey && oldKey != key)
            {
                events.Add((InvalidationsChannel, oldKey));
            }
        }

        events.AddRange(EntityEvents(change, daos.DefaultWorkspaceId));
        return events;
    }

    private static IEnumerable<(string Channel, string Data)> EntityEvents(EntityChange change, string workspaceId) => change.Entity switch
    {
        "routes" => [(InvalidationsChannel, RouterVersion)],
        "services" when change.Operation == EntityChange.Update => [(InvalidationsChannel, RouterVersion)],
        "plugins" => [(InvalidationsChannel, PluginsIteratorVersion)],
        "targets" => [(TargetsChannel, $"{change.Operation}:{Text((change.Value[UpstreamField] as JsonObject)?[IdField])}")],
        "upstreams" => [(UpstreamsChannel, $"{change.Operation}:{workspaceId}:{Text(change.Value[IdField])}:{Text(change.Value[NameField])}")],
        _ => [],
    };

    private static string Text(JsonNode? node) => node is JsonValue value && value.TryGetValue<string>(out var text) ? text : "";
}
