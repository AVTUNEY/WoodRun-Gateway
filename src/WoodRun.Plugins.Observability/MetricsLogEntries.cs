using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Logging;
using WoodRun.Pdk.Streams;

namespace WoodRun.Plugins.Observability;

internal static class MetricsLogEntries
{
    private const double MissingProxyLatency = -1;

    public static MetricsLogEntry FromContext(PluginContext context)
    {
        if (context.SerializeEdits.Count > 0)
        {
            return FromMessage(LogSerializer.Serialize(context), context.Snapshot.DefaultWorkspaceId);
        }

        var log = context.Log;
        return new MetricsLogEntry
        {
            Service = context.Service is { } service ? new MetricsService(service.Id, service.Name, service.Host) : null,
            Route = context.Route is { } route ? new MetricsRoute(route.Id, route.Name) : null,
            Consumer = context.Consumer is { } consumer ? new MetricsConsumer(consumer.Id, consumer.CustomId, consumer.Username) : null,
            WorkspaceId = context.Snapshot.DefaultWorkspaceId,
            HasRequest = true,
            HasResponse = true,
            HasLatencies = true,
            Status = context.Http.Response.StatusCode,
            RequestSize = log.RequestSize,
            ResponseSize = log.ResponseSize,
            RequestLatency = log.RequestMilliseconds,
            ProxyLatency = log.WaitingTime ?? MissingProxyLatency,
            GatewayLatency = log.GatewayLatency,
        };
    }

    public static MetricsLogEntry FromStream(StreamContext context)
    {
        if (context.SerializeEdits.Count > 0)
        {
            return FromMessage(StreamLogSerializer.Serialize(context), context.Snapshot.DefaultWorkspaceId);
        }

        return new MetricsLogEntry
        {
            Service = context.Service is { } service ? new MetricsService(service.Id, service.Name, service.Host) : null,
            Route = context.Route is { } route ? new MetricsRoute(route.Id, route.Name) : null,
            Consumer = context.Consumer is { } consumer ? new MetricsConsumer(consumer.Id, consumer.CustomId, consumer.Username) : null,
            WorkspaceId = context.Snapshot.DefaultWorkspaceId,
            HasLatencies = true,
            GatewayLatency = context.Log.GatewayLatency,
        };
    }

    public static MetricsLogEntry FromMessage(JsonObject message, string workspaceId)
    {
        var request = message["request"] as JsonObject;
        var response = message["response"] as JsonObject;
        var latencies = message["latencies"] as JsonObject;
        return new MetricsLogEntry
        {
            Service = message["service"] is JsonObject service ? new MetricsService(Text(service, "id"), Text(service, "name"), Text(service, "host")) : null,
            Route = message["route"] is JsonObject route ? new MetricsRoute(Text(route, "id"), Text(route, "name")) : null,
            Consumer = message["consumer"] is JsonObject consumer ? new MetricsConsumer(Text(consumer, "id"), Text(consumer, "custom_id"), Text(consumer, "username")) : null,
            WorkspaceId = workspaceId,
            HasRequest = request is not null,
            HasResponse = response is not null,
            HasLatencies = latencies is not null,
            Status = Number(response?["status"]),
            RequestSize = Number(request?["size"]),
            ResponseSize = Number(response?["size"]),
            RequestLatency = Number(latencies?["request"]),
            ProxyLatency = Number(latencies?["proxy"]),
            GatewayLatency = Number(latencies?["gateway"]),
        };
    }

    private static double? Number(JsonNode? node) =>
        node is JsonValue value && value.GetValueKind() == JsonValueKind.Number
            ? double.Parse(value.ToJsonString(), CultureInfo.InvariantCulture)
            : null;

    private static string? Text(JsonObject entity, string name) =>
        entity[name] is JsonValue value && value.GetValueKind() == JsonValueKind.String ? value.GetValue<string>() : null;
}
