using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using WoodRun.Admin.Http;

namespace WoodRun.Admin.Node;

internal sealed class RootEndpoint(GatewayNode node)
{
    public const string Tagline = "Welcome to " + NodeInfo.ProductName;
    public const string Edition = "community";

    private const string LogLevelKey = "log_level";
    private const string NameField = "name";

    public Task HandleAsync(HttpContext context) => new MethodTable().On(HttpMethods.Get, GetAsync).DispatchAsync(context);

    private Task GetAsync(HttpContext context)
    {
        var info = node.Info;
        var configuration = info.Configuration.DeepClone().AsObject();
        configuration[LogLevelKey] = info.LogLevel;
        var body = new JsonObject
        {
            ["tagline"] = Tagline,
            ["version"] = info.Version,
            ["edition"] = Edition,
            ["hostname"] = info.Hostname,
            ["node_id"] = info.NodeId,
            ["timers"] = new JsonObject { ["running"] = 0, ["pending"] = 0 },
            ["plugins"] = new JsonObject
            {
                ["available_on_server"] = AvailablePlugins(info),
                ["enabled_in_cluster"] = EnabledPlugins(),
            },
            ["lua_version"] = RuntimeInformation.FrameworkDescription,
            ["configuration"] = configuration,
            ["pids"] = new JsonObject
            {
                ["master"] = Environment.ProcessId,
                ["workers"] = new JsonArray(Environment.ProcessId),
            },
        };
        return AdminResponse.JsonAsync(context, StatusCodes.Status200OK, body);
    }

    private static JsonObject AvailablePlugins(NodeInfo info)
    {
        var plugins = new JsonObject();
        foreach (var (name, priority) in info.AvailablePlugins.OrderBy(static pair => pair.Key, StringComparer.Ordinal))
        {
            plugins[name] = new JsonObject { ["version"] = info.Version, ["priority"] = priority };
        }

        return plugins;
    }

    private JsonArray EnabledPlugins()
    {
        var names = node.Snapshots.Current.Plugins.JsonRows
            .Select(static row => row.TryGetProperty(NameField, out var name) && name.ValueKind == JsonValueKind.String ? name.GetString() : null)
            .OfType<string>()
            .Distinct(StringComparer.Ordinal);
        return new JsonArray([.. names.Select(static name => (JsonNode?)JsonValue.Create(name))]);
    }
}
