using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using WoodRun.Admin.Arguments;
using WoodRun.Admin.Http;
using WoodRun.Admin.Node;
using WoodRun.Core.Snapshots;

namespace WoodRun.Admin.Status;

internal sealed class StatusEndpoint(GatewayNode node)
{
    public const string ReadyMessage = "ready";
    public const string EmptyConfigurationMessage = "no configuration available (empty configuration present)";
    public const string DatabaseUnreachableMessage = "failed to connect to database";

    private const string UnitArgument = "unit";
    private const string ScaleArgument = "scale";

    public Task HandleAsync(HttpContext context) => new MethodTable().On(HttpMethods.Get, GetAsync).DispatchAsync(context);

    public Task HandleReadyAsync(HttpContext context) => new MethodTable().On(HttpMethods.Get, ReadyAsync).DispatchAsync(context);

    private async Task GetAsync(HttpContext context)
    {
        var arguments = RawArguments.Parse(context.Request.QueryString.Value);
        var (units, error) = MemoryUnits.Parse(
            RawArguments.FirstString(arguments, UnitArgument),
            RawArguments.FirstString(arguments, ScaleArgument));
        if (units is null)
        {
            await AdminResponse.MessageAsync(context, StatusCodes.Status400BadRequest, error!);
            return;
        }

        var body = new JsonObject
        {
            ["memory"] = Memory(units),
            ["server"] = node.Statistics.ToJson(),
        };
        if (node.Database is { } database)
        {
            body["database"] = new JsonObject { ["reachable"] = await database.Connector.CanConnectAsync(context.RequestAborted) };
        }
        else
        {
            body["configuration_hash"] = node.Snapshots.Current.ConfigurationHash;
        }

        await AdminResponse.JsonAsync(context, StatusCodes.Status200OK, body);
    }

    private async Task ReadyAsync(HttpContext context)
    {
        if (node.Database is { } database)
        {
            var connected = await database.Connector.CanConnectAsync(context.RequestAborted);
            await AdminResponse.MessageAsync(context, connected ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable, connected ? ReadyMessage : DatabaseUnreachableMessage);
            return;
        }

        await (node.Snapshots.Current.ConfigurationHash == ConfigSnapshot.EmptyConfigurationHash
            ? AdminResponse.MessageAsync(context, StatusCodes.Status503ServiceUnavailable, EmptyConfigurationMessage)
            : AdminResponse.MessageAsync(context, StatusCodes.Status200OK, ReadyMessage));
    }

    private static JsonObject Memory(MemoryUnits units) => new()
    {
        ["lua_shared_dicts"] = new JsonObject(),
        ["workers_lua_vms"] = new JsonArray(new JsonObject
        {
            ["http_allocated_gc"] = units.Format(GC.GetTotalMemory(forceFullCollection: false)),
            ["pid"] = Environment.ProcessId,
        }),
    };
}
